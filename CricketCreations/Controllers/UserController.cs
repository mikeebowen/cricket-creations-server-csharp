using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using CricketCreations.Interfaces;
using CricketCreations.Models;
using CricketCreations.Services;
using CricketCreationsRepository.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

// For more information on enabling Web API for empty projects, visit https://go.microsoft.com/fwlink/?LinkID=397860
namespace CricketCreations.Controllers
{
    /// <summary>
    /// Represent the UserController class.
    /// </summary>
    [Route("api/[controller]")]
    [ApiController]
    public class UserController : ControllerBase
    {
        private readonly IUserService _userService;
        private readonly ILoggerService _loggerService;
        private readonly PasswordResetQueue _passwordResetQueue;

        /// <summary>
        /// Initialize a new instance of the UserController class.
        /// </summary>
        public UserController(IUserService userService, ILoggerService loggerService, PasswordResetQueue passwordResetQueue)
        {
            _userService = userService;
            _loggerService = loggerService;
            _passwordResetQueue = passwordResetQueue;
        }

        /// <summary>
        /// Returns the controller's sample values.
        /// </summary>
        /// <returns>The sample values.</returns>
        [HttpGet]
        public IEnumerable<string> Get()
        {
            return new string[] { "value1", "value2" };
        }

        /// <summary>
        /// Retrieves a user by identifier.
        /// </summary>
        /// <param name="id">The identifier of the user.</param>
        /// <returns>An HTTP response containing the user.</returns>
        [Authorize]
        [HttpGet("{id}")]
        public async Task<IActionResult> Get(int id)
        {
            try
            {
                return new OkObjectResult(await _userService.GetUser(id));
            }
            catch (Exception ex)
            {
                return _loggerService.Error(ex);
            }
        }

        /// <summary>
        /// Authenticates a user with a username and password.
        /// </summary>
        /// <param name="checkPasswordRequest">The credentials to validate.</param>
        /// <returns>An HTTP response containing authentication data or an unauthorized result.</returns>
        [HttpPost("authenticate")]
        public async Task<IActionResult> Authenticate([FromBody] CheckPasswordRequest checkPasswordRequest)
        {
            try
            {
                User user = await _userService.CheckPassword(checkPasswordRequest.UserName, checkPasswordRequest.Password);

                if (user == null)
                {
                    return new UnauthorizedObjectResult("Login failed");
                }

                return new OkObjectResult(user);
            }
            catch (Exception ex)
            {
                return _loggerService.Error(ex);
            }
        }

        /// <summary>
        /// Exchanges a valid refresh token for authentication data.
        /// </summary>
        /// <param name="request">The user identifier and refresh token.</param>
        /// <returns>An HTTP response containing refreshed authentication data.</returns>
        [HttpPost("refresh")]
        public async Task<IActionResult> Refresh([FromBody] CheckRefreshTokenRequest request)
        {
            try
            {
                AuthenticationResponse res = await _userService.CheckRefreshToken(request.Id, request.RefreshToken);

                if (res == null)
                {
                    return new UnauthorizedObjectResult("Token authentication failed");
                }

                return new OkObjectResult(res);
            }
            catch (Exception ex)
            {
                return _loggerService.Error(ex);
            }
        }

        // Uncomment this if you want to enable new user registration
        // POST api/<UserController>
        // [HttpPost]
        // public async Task<IActionResult> Post([FromBody] NewUser newUser)
        // {
        //    try
        //    {
        //        User createdUser = await _userService.Create(newUser);
        //        return new CreatedResult($"api/user/{createdUser.Id}", createdUser);
        //    }
        //    catch (DbUpdateException ex)
        //    {
        //        return _loggerService.Info(ex);
        //    }
        //    catch (Exception ex)
        //    {
        //        return _loggerService.Error(ex);
        //    }
        // }

        /// <summary>
        /// Updates the authenticated user's profile.
        /// </summary>
        /// <param name="user">The profile data to update.</param>
        /// <returns>An HTTP response indicating whether the profile was updated.</returns>
        [Authorize]
        [HttpPatch]
        public async Task<IActionResult> Patch([FromBody] NewUser user)
        {
            try
            {
                (bool isInt, int id) = _userService.GetId(User);

                if (!isInt)
                {
                    return new BadRequestResult();
                }

                User newUser = await _userService.Update(user, id);
                if (newUser != null)
                {
                    return new StatusCodeResult(StatusCodes.Status204NoContent);
                }
                else
                {
                    return new StatusCodeResult(StatusCodes.Status500InternalServerError);
                }
            }
            catch (DbUpdateException ex)
            {
                return _loggerService.Info(ex);
            }
            catch (Exception ex)
            {
                return _loggerService.Error(ex);
            }
        }

        /// <summary>
        /// Handles a user deletion request.
        /// </summary>
        /// <param name="id">The identifier of the user.</param>
        [HttpDelete("{id}")]
        public void Delete(int id)
        {
        }

        /// <summary>
        /// Changes the authenticated user's password.
        /// </summary>
        /// <param name="user">The new password details.</param>
        /// <returns>An HTTP response indicating whether the password was changed.</returns>
        [Authorize]
        [HttpPost("password")]
        public async Task<IActionResult> UpdatePassword([FromBody] NewUser user)
        {
            (bool isInt, int id) = _userService.GetId(User);

            if (!isInt)
            {
                return new BadRequestResult();
            }

            bool updated = await _userService.UpdatePassword(id, user.Password);

            if (updated)
            {
                return new StatusCodeResult(StatusCodes.Status200OK);
            }

            return new BadRequestResult();
        }

        /// <summary>
        /// Logs out the authenticated user.
        /// </summary>
        /// <returns>An HTTP response indicating the logout result.</returns>
        [Authorize]
        [HttpDelete("logout")]
        public async Task<IActionResult> Logout()
        {
            try
            {
                (bool isInt, int id) = _userService.GetId(User);

                if (!isInt)
                {
                    return new BadRequestResult();
                }

                await _userService.Logout(id);

                return new StatusCodeResult(StatusCodes.Status204NoContent);
            }
            catch (DbUpdateException ex)
            {
                return _loggerService.Info(ex);
            }
            catch (Exception ex)
            {
                return _loggerService.Error(ex);
            }
        }

        /// <summary>
        /// Queues a password reset code request for the supplied email address.
        /// </summary>
        /// <param name="emailAddress">The email address to send a reset code to.</param>
        /// <returns>An HTTP response acknowledging the request.</returns>
        [HttpPost("set-reset-code")]
        public IActionResult SetResetCode([FromBody] PasswordReset emailAddress)
        {
            try
            {
                if (emailAddress?.EmailAddress != null &&
                    emailAddress.EmailAddress.Length <= 200 &&
                    !string.IsNullOrWhiteSpace(emailAddress.EmailAddress) &&
                    !_passwordResetQueue.TryEnqueue(emailAddress.EmailAddress))
                {
                    throw new InvalidOperationException("Password reset queue is full.");
                }
            }
            catch (Exception ex)
            {
                _loggerService.Error(ex);
            }

            return Ok();
        }

        /// <summary>
        /// Validates a password reset code for a user.
        /// </summary>
        /// <param name="id">The identifier of the user.</param>
        /// <param name="passwordReset">The reset code to validate.</param>
        /// <returns>An HTTP response containing the user or an error result.</returns>
        [HttpPost("validate-reset-code/{id}")]
        public async Task<IActionResult> ValidateResetCode(int id, [FromBody] PasswordReset passwordReset)
        {
            try
            {
                User user = await _userService.ValidateResetCode(id, passwordReset.ResetCode);

                if (user == null)
                {
                    return new UnauthorizedObjectResult("Login failed");
                }

                return new OkObjectResult(user);
            }
            catch (ResetCodeRateLimitException ex)
            {
                Response.Headers.RetryAfter = Math.Ceiling(ex.RetryAfter.TotalSeconds).ToString(System.Globalization.CultureInfo.InvariantCulture);
                return StatusCode(StatusCodes.Status429TooManyRequests);
            }
            catch (Exception ex)
            {
                return _loggerService.Error(ex);
            }
        }
    }
}
