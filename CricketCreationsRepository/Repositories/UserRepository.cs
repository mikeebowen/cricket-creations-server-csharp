using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Net;
using System.Net.Mail;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using AutoMapper;
using CricketCreationsDatabase;
using CricketCreationsDatabase.Models;
using CricketCreationsRepository.Interfaces;
using CricketCreationsRepository.Models;
using Microsoft.AspNetCore.Cryptography.KeyDerivation;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.Logging.Abstractions;
using SendGrid;
using SendGrid.Helpers.Mail;

namespace CricketCreationsRepository.Repositories
{
    public class UserRepository : IUserRepository
    {
        private static readonly MapperConfiguration _config = new MapperConfiguration(
            c =>
        {
            c.CreateMap<User, UserDTO>()
                .ForMember(dest => dest.BlogPosts, opt => opt.Ignore())
                .ForMember(dest => dest.Tags, opt => opt.Ignore())
                .ReverseMap()
                .ForMember(dest => dest.BlogPosts, opt => opt.Ignore())
                .ForMember(dest => dest.Tags, opt => opt.Ignore())
                .ForMember(dest => dest.Salt, opt => opt.Ignore())
                .ForMember(dest => dest.Password, opt => opt.Ignore())
                .ForAllMembers(opts => opts.Condition((src, dest, srcMember) => srcMember != null));
        },
            NullLoggerFactory.Instance);

        private static readonly IMapper _mapper = _config.CreateMapper();

        private readonly CricketCreationsContext _context;
        private readonly Func<DateTime> _now;

        public UserRepository(CricketCreationsContext context)
            : this(context, () => DateTime.Now)
        {
        }

        internal UserRepository(CricketCreationsContext context, Func<DateTime> now)
        {
            _context = context;
            _now = now;
        }

        /// <summary>
        /// Hashes a password using the supplied salt.
        /// </summary>
        /// <param name="password">The password to hash.</param>
        /// <param name="salt">The salt used when hashing the password.</param>
        /// <returns>The password hash.</returns>
        public static string HashPassword(string password, byte[] salt)
        {
            return Convert.ToBase64String(KeyDerivation.Pbkdf2(
            password: password,
            salt: salt,
            prf: KeyDerivationPrf.HMACSHA1,
            iterationCount: 10000,
            numBytesRequested: 256 / 8));
        }

        /// <inheritdoc />
        public async Task<UserDTO> GetUser(int id)
        {
            User user = await _context.User.Where(u => u.Id == id).FirstOrDefaultAsync();
            return _convertToUserDTO(user);
        }

        /// <inheritdoc />
        public async Task<bool> UpdatePassword(int userId, string password)
        {
            User user = await _context.FindAsync<User>(userId);

            if (user != null)
            {
                user.Salt = _getSalt();
                user.Password = HashPassword(password, user.Salt);

                await _context.SaveChangesAsync();
                return true;
            }
            else
            {
                return false;
            }
        }

        /// <inheritdoc />
        public async Task<UserDTO> CheckPassword(string userName, string password)
        {
            User user = await _context.User.Where(u => u.Email == userName || u.UserName == userName).FirstOrDefaultAsync();

            if (user == null)
            {
                return null;
            }

            if (HashPassword(password, user.Salt) == user.Password)
            {
                return _convertToUserDTO(user);
            }

            return null;
        }

        /// <inheritdoc />
        public async Task<UserDTO> CheckRefreshToken(int id, string token)
        {
            User user = await _context.User.FindAsync(id);

            if (user == null)
            {
                throw new KeyNotFoundException($"User with ID {id} was not found.");
            }

            int dateDiff = DateTime.Compare(user.RefreshTokenExpiration, DateTime.Now);

            if (HashPassword(token, user.Salt) == user.RefreshToken && dateDiff > 0)
            {
                return _convertToUserDTO(user);
            }
            else
            {
                return null;
            }
        }

        /// <inheritdoc />
        public async Task<UserDTO> Update(UserDTO userDTO)
        {
            User user = await _context.User.FindAsync(userDTO.Id);
            if (user != null)
            {
                User updatedUser = _convertToUser(userDTO);
                PropertyInfo[] propertyInfos = user.GetType().GetProperties();
                foreach (PropertyInfo property in propertyInfos)
                {
                    var val = property.GetValue(updatedUser);
                    if (val != null)
                    {
                        if (
                                !(property.Name != "Id" && int.TryParse(val.ToString(), out int res) && res < 1) &&
                                property.Name != "Created" &&
                                property.Name != "LastUpdated" &&
                                property.Name != "ResetCodeFailedAttempts" &&
                                property.Name != "ResetCodeAttemptWindowStartUtc")
                        {
                            property.SetValue(user, val);
                        }
                    }
                }

                await _context.SaveChangesAsync();
                return _convertToUserDTO(user);
            }

            return null;
        }

        /// <inheritdoc />
        public async Task<bool> IsValidId(int id)
        {
            User user = await _context.User.FindAsync(id);

            return user != null;
        }

        /// <inheritdoc />
        public async Task<UserDTO> Create(UserDTO userDTO, string password)
        {
            User user = _convertToUser(userDTO);
            user.BlogPosts = new List<BlogPost>();
            user.Tags = new List<Tag>();
            user.Salt = _getSalt();
            user.Password = HashPassword(password, user.Salt);

            User newUser = _context.User.Add(user).Entity;

            await _context.SaveChangesAsync();

            return _convertToUserDTO(newUser);
        }

        /// <inheritdoc />
        public async Task<bool> Logout(int id)
        {
            User user = await _context.User.FindAsync(id);
            user.RefreshToken = null;

            await _context.SaveChangesAsync();
            return true;
        }

        /// <inheritdoc />
        public async Task<bool> SetResetPasswordCode(string toEmail)
        {
            if (toEmail == null || new EmailAddressAttribute().IsValid(toEmail) == false)
            {
                return false;
            }

            User user = await _context.User.Where(u => u.Email == toEmail).FirstOrDefaultAsync();

            string resetCode = RandomNumberGenerator.GetInt32(0, 10_000_000).ToString("D7");

            string fromEmail = Environment.GetEnvironmentVariable("ADMIN_EMAIL");

            if (user != null)
            {
                user.ResetCode = HashPassword(resetCode, user.Salt);
                user.ResetCodeExpiration = DateTime.Now.AddHours(1);

                await _context.SaveChangesAsync();

                string apiKey = Environment.GetEnvironmentVariable("EMAIL_API_KEY");
                SendGridClient client = new SendGridClient(apiKey);
                EmailAddress from = new EmailAddress(Environment.GetEnvironmentVariable("ADMIN_EMAIL"), Environment.GetEnvironmentVariable("ADMIN_NAME"));
                string subject = "mikeebowen.com password reset";
                EmailAddress to = new EmailAddress(toEmail, string.Concat(user.Name, " ", user.Surname));
                string plainTextContent = string.Empty;
                string htmlContent = string.Concat(
                    "<h1>Use this code to reset your password for mikeebowen.com</h1><h2>This code will expire in 1 hour</h2><br><p>",
                    resetCode,
                    "</p><br><p>Follow this link to enter the code and reset your password</p><p><a href=\"",
                    Environment.GetEnvironmentVariable("SITE_BASE"),
                    "\">",
                    Environment.GetEnvironmentVariable("SITE_BASE"),
                    "/password-reset/",
                    user.Id,
                    "</a></p><br><p>If you did not request to reset your password, please ignore this email</p>");
                SendGridMessage msg = MailHelper.CreateSingleEmail(from, to, subject, plainTextContent, htmlContent);
                Response response = await client.SendEmailAsync(msg).ConfigureAwait(false);

                EnsurePasswordResetDeliverySucceeded(response);
                return true;
            }
            else
            {
                return false;
            }
        }

        /// <inheritdoc />
        public async Task<UserDTO> ValidateResetCode(int id, string resetCode)
        {
            using IDbContextTransaction transaction = await _context.Database.BeginTransactionAsync();
            User user = await _context.User
                .FromSqlInterpolated($"SELECT * FROM [User] WITH (UPDLOCK, ROWLOCK) WHERE [Id] = {id}")
                .SingleOrDefaultAsync();

            if (user == null)
            {
                return null;
            }

            UserDTO result = ValidateResetCode(user, resetCode, _now());
            await _context.SaveChangesAsync();
            await transaction.CommitAsync();
            return result;
        }

        internal static UserDTO ValidateResetCode(User user, string resetCode, DateTime now)
        {
            DateTime nowUtc = now.ToUniversalTime();
            TimeSpan window = TimeSpan.FromMinutes(15);
            if (user.ResetCodeAttemptWindowStartUtc.HasValue &&
                nowUtc < user.ResetCodeAttemptWindowStartUtc.Value.Add(window))
            {
                if (user.ResetCodeFailedAttempts >= 5)
                {
                    throw new ResetCodeRateLimitException(user.ResetCodeAttemptWindowStartUtc.Value.Add(window) - nowUtc);
                }
            }
            else
            {
                user.ResetCodeFailedAttempts = 0;
                user.ResetCodeAttemptWindowStartUtc = null;
            }

            if (resetCode != null && HashPassword(resetCode, user.Salt) == user.ResetCode && DateTime.Compare(now, user.ResetCodeExpiration) < 0)
            {
                user.ResetCodeExpiration = new DateTime(2000, 01, 01);
                user.ResetCode = null;
                user.ResetCodeFailedAttempts = 0;
                user.ResetCodeAttemptWindowStartUtc = null;
                return _convertToUserDTO(user);
            }

            user.ResetCodeAttemptWindowStartUtc ??= nowUtc;
            user.ResetCodeFailedAttempts++;
            return null;
        }

        /// <summary>
        /// Throws when SendGrid rejects a password reset delivery.
        /// </summary>
        /// <param name="response">The response returned by SendGrid.</param>
        internal static void EnsurePasswordResetDeliverySucceeded(Response response)
        {
            if (response == null)
            {
                throw new PasswordResetDeliveryException(HttpStatusCode.InternalServerError);
            }

            if (!response.IsSuccessStatusCode)
            {
                throw new PasswordResetDeliveryException(response.StatusCode);
            }
        }

        private static User _convertToUser(UserDTO userDTO)
        {
            if (userDTO == null)
            {
                return null;
            }

            return _mapper.Map<User>(userDTO);
        }

        private static UserDTO _convertToUserDTO(User user)
        {
            if (user == null)
            {
                return null;
            }

            return _mapper.Map<UserDTO>(user);
        }

        private static byte[] _getSalt()
        {
            byte[] bytes = new byte[128 / 8];
            using (var rng = RandomNumberGenerator.Create())
            {
                rng.GetBytes(bytes);
            }

            return bytes;
        }
    }
}
