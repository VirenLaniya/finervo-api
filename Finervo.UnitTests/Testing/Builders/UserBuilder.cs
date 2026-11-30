using Finervo.Core.Entities;
using Finervo.UnitTests.Testing.Constants;
using System;
using System.Collections.Generic;
using System.Text;

namespace Finervo.UnitTests.Testing.Builders
{
    public sealed class UserBuilder
    {
        private string _firstName = TestUsers.FirstName;
        private string _lastName = TestUsers.LastName;
        private string _email = TestUsers.Email;
        private string _userName = TestUsers.Username;
        private string _passwordHash = TestUsers.PasswordHash;
        private bool _emailVerificationRequired = true;

        public UserBuilder WithFirstName(string firstName)
        {
            _firstName = firstName;
            return this;
        }

        public UserBuilder WithLastName(string lastName)
        {
            _lastName = lastName;
            return this;
        }

        public UserBuilder WithEmail(string email)
        {
            _email = email;
            return this;
        }

        public UserBuilder WithUserName(string userName)
        {
            _userName = userName;
            return this;
        }

        public UserBuilder WithPasswordHash(string passwordHash)
        {
            _passwordHash = passwordHash;
            return this;
        }

        public UserBuilder AsVerified()
        {
            _emailVerificationRequired = false;
            return this;
        }

        public User Build()
        {
            var result = User.Create(
                    _firstName,
                    _lastName,
                    _email,
                    _userName,
                    _passwordHash,
                    _emailVerificationRequired
                );

            return result.Data!;
        }
    }
}
