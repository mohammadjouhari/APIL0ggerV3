using IDoc.Identity.Domain.Accounts;
using Microsoft.AspNetCore.Identity;
using System;
using System.Collections.Generic;
using System.Text;


namespace IDoc.Identity.Security
{
    internal sealed class PasswordVerifier : IPasswordVerifier
    {

        private readonly IPasswordHasher<User> _passwordHasher;

        public PasswordVerifier(IPasswordHasher<User> passwordHasher)
        {
            _passwordHasher = passwordHasher;
        }

        public bool Verify(User user, string providedPassword)
        {   
            var passwordHash = user?.PasswordCredential?.PasswordHash;
            if (user is null || string.IsNullOrWhiteSpace(passwordHash) || string.IsNullOrEmpty(providedPassword))
            {
                return false;
            }

            var result = _passwordHasher.VerifyHashedPassword(user, passwordHash, providedPassword);
            return result is PasswordVerificationResult.Success or PasswordVerificationResult.SuccessRehashNeeded;
        }
    }
}
