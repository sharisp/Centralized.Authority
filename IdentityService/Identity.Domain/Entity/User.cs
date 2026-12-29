using Domain.SharedKernel.HelperFunctions;
using Identity.Domain.Events;
using Identity.Domain.ValueObject;
using Microsoft.AspNetCore.Identity;
using System.Security.Cryptography;
using System.Text;


namespace Identity.Domain.Entity
{
    public class User : BaseAuditableEntity, IAggregateRoot
    {
        private static readonly PasswordHasher<User> _passwordHasher = new PasswordHasher<User>();
        //For EF Core Use
        private User()
        {
        }
        public string UserName { get; private set; } = default!;
        public string? RealName { get; private set; } = default!;
        public string? PasswordHash { get; private set; } = default!;
        public string? Email { get; private set; } = default!;
        public PhoneNumber? Phone { get; private set; } = default!;

        public string? NickName { get; private set; } = default!;

        //  public string? Description { get; private set; }
        public List<Role> Roles { get; private set; } = new List<Role>();

        public UserAccessFail? AccessFail { get; private set; }
        public string? RefreshToken { get; private set; }
        public DateTimeOffset? RefreshTokenExpireAt { get; private set; }

        public bool IsOAuth { get; init; } = false;
        public User(string userName, string email, string passwordHash="", PhoneNumber? phone = null, string? nickName = null, string? realName = null, string? description = null, bool isOAuth = false)
        {
            // if (!string.IsNullOrEmpty(passwordHash))
            //{
            PasswordHash = _passwordHasher.HashPassword(this, passwordHash);
            // PasswordHash = HashHelper.ComputeMd5Hash(passwordHash??"");
            // }
            NickName = nickName;
            UserName = userName;
            RealName = realName;
            Email = email;
            Phone = phone;
            Description = description;
            IsOAuth = isOAuth;
            AccessFail = new UserAccessFail(this);
            AddDomainEvent(new UserAddEvents(this));

        }

        public bool CheckPassword(string password)
        {
            if (string.IsNullOrEmpty(PasswordHash))
            {
                return false;
            }
            if (IsLeagencyMD5Hash(PasswordHash))
            {
                if (IsFixedTimeEquals(HashHelper.ComputeMd5Hash(password), PasswordHash))
                {
                    PasswordHash = _passwordHasher.HashPassword(this, password);
                    return true;
                }
            }

            var result = _passwordHasher.VerifyHashedPassword(this, PasswordHash, password);
            if (result == PasswordVerificationResult.SuccessRehashNeeded)
            {
                PasswordHash = _passwordHasher.HashPassword(this, password);
            }
            return result != PasswordVerificationResult.Failed;
        }
        private static bool IsLeagencyMD5Hash(string passwordHash)
        {
            return passwordHash.Length == 32 && passwordHash.All(Uri.IsHexDigit);
        }
        private bool IsFixedTimeEquals(string a, string b)
        {
            return CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(a), Encoding.UTF8.GetBytes(b));
        }
        public void SetRefreshToken(string refreshToken, DateTimeOffset refreshTokenExpireAt)
        {
            RefreshToken = refreshToken;
            RefreshTokenExpireAt = refreshTokenExpireAt;
            AddDomainEvent(new UserUpdateEvents(this));
        }

        public bool IsRefreshTokenValid(string refreshToken)
        {
            if (string.IsNullOrEmpty(refreshToken) || string.IsNullOrEmpty(RefreshToken))
            {
                return false;
            }
            return IsFixedTimeEquals(RefreshToken, refreshToken) && RefreshTokenExpireAt.HasValue && RefreshTokenExpireAt.Value > DateTimeOffset.UtcNow;
        }
        public void ClearRefreshToken()
        {
            RefreshToken = null;
            RefreshTokenExpireAt = DateTimeOffset.MinValue;
            AddDomainEvent(new UserUpdateEvents(this));
        }
        public void ChangeUserName(string userName)
        {
            UserName = userName;
            AddDomainEvent(new UserUpdateEvents(this));
        }
        public void ChangeNickName(string nickName)
        {
            NickName = nickName;

            AddDomainEvent(new UserUpdateEvents(this));
        }

        public void ChangeRealName(string realName)
        {
            RealName = realName;

            AddDomainEvent(new UserUpdateEvents(this));
        }

        public void ChangeEmail(string email)
        {
            Email = email;

            AddDomainEvent(new UserUpdateEvents(this));
        }
        public void ChangePassword(string password, bool isFirst = false)
        {
            PasswordHash = _passwordHasher.HashPassword(this, password);
            if (isFirst == false)
            {
                AddDomainEvent(new UserUpdateEvents(this));
            }
        }

        public void ChangePhone(PhoneNumber phone)
        {
            Phone = phone;

            AddDomainEvent(new UserUpdateEvents(this));
        }
        public void InitializeAccessFailIfNeeded()
        {
            if (AccessFail == null)
            {
                AccessFail = new UserAccessFail(this);
            }
        }

        public void RecordSuccessfulLogin()
        {
            AddDomainEvent(new LoginSuccessEvent(this));
        }
        public void AddRoles(List<Role> roles)
        {
            if (Roles == null)
            {
                Roles = new List<Role>();
            }

            Roles.AddRange(roles);

        }
        public void AddRole(Role role)
        {
            if (Roles == null)
            {
                Roles = new List<Role>();
            }
            if (!Roles.Any(r => r.Id == role.Id))
            {
                Roles.Add(role);
            }
        }

    }


}