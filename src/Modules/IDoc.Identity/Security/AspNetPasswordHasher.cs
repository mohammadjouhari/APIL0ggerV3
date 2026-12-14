using IDoc.Identity.Domain.Accounts;
using Microsoft.AspNetCore.Identity;
using System;
using System.Collections.Generic;
using System.Text;

namespace IDoc.Identity.Security

{
    internal interface IPasswordHasher
    {

        string HashAlgorithmName { get; }
        string Hash(string plainPassword);
        bool Verify(string passwordHash, string plainPassword);
    }

    internal sealed class AspNetPasswordHasher : IPasswordHasher
    {
        private readonly PasswordHasher<User> _innerHasher = new();
        private static readonly User DummyUser = new();

        public string HashAlgorithmName => "PBKDF2-HMACSHA256";

        public string Hash(string plainPassword)
            => _innerHasher.HashPassword(DummyUser, plainPassword);

        public bool Verify(string passwordHash, string plainPassword)
            => _innerHasher.VerifyHashedPassword(DummyUser, passwordHash, plainPassword)
                is PasswordVerificationResult.Success
                or PasswordVerificationResult.SuccessRehashNeeded;
    }
}
