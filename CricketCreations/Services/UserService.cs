using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using AutoMapper;
using CricketCreations.Interfaces;
using CricketCreations.Models;
using CricketCreationsRepository.Interfaces;
using CricketCreationsRepository.Models;
using Microsoft.Extensions.Logging.Abstractions;

namespace CricketCreations.Services
{
    /// <summary>
    /// Represent the Role enum.
    /// </summary>
    public enum Role
    {
        /// <summary>
        /// Represent the Administrator value.
        /// </summary>
        Administrator,
        /// <summary>
        /// Represent the User value.
        /// </summary>
        User,
    }

    /// <summary>
    /// Represent the UserService class.
    /// </summary>
    public class UserService : IUserService
    {
        private static readonly MapperConfiguration _config = new MapperConfiguration(
            config =>
        {
            config.CreateMap<User, UserDTO>()
                .ForMember(dest => dest.Salt, options => options.Ignore())
                .ReverseMap()
                .ForMember(dest => dest.Token, options => options.Ignore());

            config.CreateMap<UserDTO, NewUser>().ReverseMap().ForAllMembers(opts => opts.Condition((src, dest, srcMember) => srcMember != null));
        },
            NullLoggerFactory.Instance);

        private static readonly IMapper _mapper = _config.CreateMapper();

        private readonly IUserRepository _userRepository;
        private readonly IJwtService _jwtService;

        /// <summary>
        /// Initialize a new instance of the UserService class.
        /// </summary>
        public UserService(IUserRepository userRepository, IJwtService jwtService)
        {
            _userRepository = userRepository;
            _jwtService = jwtService;
        }

        /// <inheritdoc />
        public async Task<User> GetUser(int id)
        {
            UserDTO userDTO = await _userRepository.GetUser(id);
            return _convertToUser(userDTO);
        }

        /// <inheritdoc />
        public async Task<User> CheckPassword(string userName, string password)
        {
            UserDTO userDTO = await _userRepository.CheckPassword(userName, password);
            if (userDTO == null)
            {
                return null;
            }

            return await _setTokens(userDTO);
        }

        /// <inheritdoc />
        public async Task<AuthenticationResponse> CheckRefreshToken(int id, string refreshToken)
        {
            UserDTO userDTO = await _userRepository.CheckRefreshToken(id, refreshToken);

            if (userDTO == null)
            {
                return null;
            }

            return await _generateTokens(userDTO);
        }

        /// <inheritdoc />
        public async Task<User> Create(NewUser newUser)
        {
            UserDTO userDTO = _convertToUserDTO(newUser);
            UserDTO newUserDTO = await _userRepository.Create(userDTO, newUser.Password);

            if (newUserDTO == null)
            {
                return null;
            }

            AuthenticationResponse authenticationResponse = await _generateTokens(newUserDTO);
            User user = _convertToUser(newUserDTO);
            user.RefreshToken = authenticationResponse.RefreshToken;
            user.RefreshTokenExpiration = newUserDTO.RefreshTokenExpiration;
            user.Token = authenticationResponse.Token;
            return user;
        }

        /// <inheritdoc />
        public async Task<bool> IsValidId(int id)
        {
            return await _userRepository.IsValidId(id);
        }

        /// <inheritdoc />
        public async Task<User> Update(NewUser user, int id)
        {
            UserDTO updatedUserDTO = _convertToUserDTO(user);
            updatedUserDTO.Id = id;

            UserDTO userDTO = await _userRepository.Update(updatedUserDTO);

            return _convertToUser(userDTO);
        }

        /// <inheritdoc />
        public async Task<bool> UpdatePassword(int userId, string password)
        {
            return await _userRepository.UpdatePassword(userId, password);
        }

        /// <inheritdoc />
        public async Task<bool> Logout(int id)
        {
            return await _userRepository.Logout(id);
        }

        /// <inheritdoc />
        public (bool IdBool, int IdInt) GetId(ClaimsPrincipal user)
        {
            List<Claim> claims = user.Claims.ToList();
            string idStr = claims?.FirstOrDefault(c => c.Type.Equals("Id", StringComparison.OrdinalIgnoreCase))?.Value;
            bool isInt = int.TryParse(idStr, out int id);

            return (isInt, id);
        }

        /// <inheritdoc />
        public async Task<bool> SetResetPasswordCode(string emailAddress)
        {
            return await _userRepository.SetResetPasswordCode(emailAddress);
        }

        /// <inheritdoc />
        public async Task<User> ValidateResetCode(int id, string resetCode)
        {
            if (resetCode == null)
            {
                return null;
            }

            UserDTO userDTO = await _userRepository.ValidateResetCode(id, resetCode);

            if (userDTO == null)
            {
                return null;
            }

            return await _setTokens(userDTO);
        }

        private static UserDTO _convertToUserDTO(NewUser newUser)
        {
            if (newUser == null)
            {
                return null;
            }

            UserDTO userDTO = _mapper.Map<UserDTO>(newUser);
            return userDTO;
        }

        private static User _convertToUser(UserDTO userDTO)
        {
            if (userDTO == null)
            {
                return null;
            }

            return _mapper.Map<User>(userDTO);
        }

        private async Task<AuthenticationResponse> _generateTokens(UserDTO userDTO)
        {
            string token = _jwtService.GenerateSecurityToken(userDTO);
            string refreshToken = _jwtService.GenerateRefreshToken();
            userDTO.RefreshToken = refreshToken;
            userDTO.RefreshTokenExpiration = DateTime.Now.AddDays(7);
            await _userRepository.Update(userDTO);

            return new AuthenticationResponse()
            {
                Token = token,
                RefreshToken = refreshToken,
                Avatar = userDTO.Avatar,
            };
        }

        private async Task<User> _setTokens(UserDTO userDTO)
        {
            AuthenticationResponse authenticationResponse = await _generateTokens(userDTO);
            User user = _convertToUser(userDTO);
            user.RefreshToken = authenticationResponse.RefreshToken;
            user.RefreshTokenExpiration = userDTO.RefreshTokenExpiration;
            user.Token = authenticationResponse.Token;

            return user;
        }
    }
}
