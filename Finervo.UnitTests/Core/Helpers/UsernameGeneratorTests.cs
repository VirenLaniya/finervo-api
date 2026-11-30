using Finervo.Core.Entities;
using Finervo.Core.Helpers;
using System;
using System.Collections.Generic;
using System.Text;

namespace Finervo.UnitTests.Core.Helpers
{
    public sealed class UsernameGeneratorTests
    {
        [Fact]
        public void Generate_ShouldCreateUsernameWithExpectedFormat()
        {
            var username = UsernameGenerator.Generate("John", "Smith");

            AssertUsernameSuffixIsValid(username, "john.smith");
        }

        [Fact]
        public void Generate_ShouldConvertNamesToLowercase()
        {
            var username = UsernameGenerator.Generate("JOHN", "SMITH");

            AssertUsernameSuffixIsValid(username, "john.smith");
        }

        [Fact]
        public void Generate_ShouldRemoveWhitespaceAndPunctuation()
        {
            var username = UsernameGenerator.Generate(
                "John Paul",
                "O'Connor-Smith");

            AssertUsernameSuffixIsValid(username, "johnpaul.oconnorsmith");
        }

        [Fact]
        public void Generate_ShouldPreserveLettersDigitsAndUnderscores()
        {
            var username = UsernameGenerator.Generate(
                "John_123",
                "Smith_456");

            AssertUsernameSuffixIsValid(username, "john_123.smith_456");
        }

        [Fact]
        public void Generate_ShouldPreserveUnicodeLettersAndDigits()
        {
            var username = UsernameGenerator.Generate(
                "Jöhn",
                "Smïth2");

            AssertUsernameSuffixIsValid(username, "jöhn.smïth2");
        }

        [Fact]
        public void Generate_ShouldGenerateFourDigitNumericSuffix()
        {
            var username = UsernameGenerator.Generate("John", "Smith");

            var separatorIndex = username.LastIndexOf('_');

            Assert.True(separatorIndex > 0);

            var suffix = username[(separatorIndex + 1)..];

            Assert.Equal(4, suffix.Length);
            Assert.True(int.TryParse(suffix, out var numericSuffix));
            Assert.InRange(numericSuffix, 1000, 9998);
        }

        [Fact]
        public void GenerateFromEmail_ShouldUseEmailPrefix()
        {
            var username = UsernameGenerator.GenerateFromEmail(
                "john.smith@example.com");

            AssertUsernameSuffixIsValid(username, "johnsmith");
        }

        [Fact]
        public void GenerateFromEmail_ShouldConvertPrefixToLowercase()
        {
            var username = UsernameGenerator.GenerateFromEmail(
                "JOHN.SMITH@example.com");

            AssertUsernameSuffixIsValid(username, "johnsmith");
        }

        [Fact]
        public void GenerateFromEmail_ShouldRemoveInvalidCharactersFromPrefix()
        {
            var username = UsernameGenerator.GenerateFromEmail(
                "john.smith+finance@example.com");

            AssertUsernameSuffixIsValid(username, "johnsmithfinance");
        }

        [Fact]
        public void GenerateFromEmail_ShouldPreserveUnderscoresInPrefix()
        {
            var username = UsernameGenerator.GenerateFromEmail(
                "john_smith@example.com");

            AssertUsernameSuffixIsValid(username, "john_smith");
        }

        [Fact]
        public void GenerateFromEmail_ShouldGenerateFourDigitNumericSuffix()
        {
            var username = UsernameGenerator.GenerateFromEmail(
                "john@example.com");

            var separatorIndex = username.LastIndexOf('_');

            Assert.True(separatorIndex > 0);

            var suffix = username[(separatorIndex + 1)..];

            Assert.Equal(4, suffix.Length);
            Assert.True(int.TryParse(suffix, out var numericSuffix));
            Assert.InRange(numericSuffix, 1000, 9998);
        }

        [Fact]
        public void Generate_ShouldReturnExpectedShape_WhenInputsContainOnlyPunctuation()
        {
            var username = UsernameGenerator.Generate("!!!", "@@@");

            AssertUsernameSuffixIsValid(username, ".");
        }

        [Fact]
        public void GenerateFromEmail_ShouldUseEntireValue_WhenEmailHasNoAtSymbol()
        {
            var username = UsernameGenerator.GenerateFromEmail("john.smith");

            AssertUsernameSuffixIsValid(username, "johnsmith");
        }

        private static void AssertUsernameSuffixIsValid(
            string username,
            string expectedPrefix)
        {
            Assert.StartsWith($"{expectedPrefix}_", username);

            var suffix = username[(expectedPrefix.Length + 1)..];

            Assert.Equal(4, suffix.Length);
            Assert.True(int.TryParse(suffix, out var numericSuffix));
            Assert.InRange(numericSuffix, 1000, 9998);
        }
    }
}
