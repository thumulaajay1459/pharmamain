using NUnit.Framework;
using Microsoft.EntityFrameworkCore.InMemory;
using PharmacyManagement.Data;
using PharmacyManagement.DTOs;
using PharmacyManagement.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using System.Threading.Tasks;
using System;
using System.Collections.Generic;
using System.Linq;

namespace PharmacyManagement.Tests
{
    [TestFixture]
    public class AuthServiceTests
    {
        private AuthService _authService = null!;
        private DataContext _context = null!;
        private IConfiguration _config = null!;

        [SetUp]
        public void Setup()
        {
            var options = new DbContextOptionsBuilder<DataContext>()
                .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
                .Options;
            _context = new DataContext(options);

            var inMemorySettings = new Dictionary<string, string> {
                {"Jwt:Key", "testkeytestkeytestkeytestkey123456"}, // 32+ chars
                {"Jwt:Issuer", "testissuer"},
                {"Jwt:Audience", "testaudience"}
            };
            _config = new ConfigurationBuilder()
                .AddInMemoryCollection(inMemorySettings.Select(kv => new KeyValuePair<string, string?>(kv.Key, kv.Value)))
                .Build();

            var validator = new RegisterDtoValidator();
            _authService = new AuthService(_context, _config, validator);
        }

        [Test]
        public void Register_UsernameTooShort_ThrowsException()
        {
            var dto = new RegisterDto { Username = "abc1", Password = "Password1!", Role = "Supplier" };
            var ex = Assert.ThrowsAsync<Exception>(async () => await _authService.Register(dto));
            Assert.That(ex?.Message, Does.Contain("at least 6 characters"));
        }

        [Test]
        public void Register_UsernameNoDigit_ThrowsException()
        {
            var dto = new RegisterDto { Username = "abcdef", Password = "Password1!", Role = "Supplier" };
            var ex = Assert.ThrowsAsync<Exception>(async () => await _authService.Register(dto));
            Assert.That(ex?.Message, Does.Contain("at least 6 characters"));
        }

        [Test]
        public void Register_PasswordTooShort_ThrowsException()
        {
            var dto = new RegisterDto { Username = "abcde1", Password = "P1!a", Role = "Supplier" };
            var ex = Assert.ThrowsAsync<Exception>(async () => await _authService.Register(dto));
            Assert.That(ex?.Message, Does.Contain("at least 6 characters"));
        }

        [Test]
        public void Register_PasswordNoUppercase_ThrowsException()
        {
            var dto = new RegisterDto { Username = "abcde1", Password = "password1!", Role = "Supplier" };
            var ex = Assert.ThrowsAsync<Exception>(async () => await _authService.Register(dto));
            Assert.That(ex?.Message, Does.Contain("one uppercase"));
        }

        [Test]
        public void Register_PasswordNoDigit_ThrowsException()
        {
            var dto = new RegisterDto { Username = "abcde1", Password = "Password!", Role = "Supplier" };
            var ex = Assert.ThrowsAsync<Exception>(async () => await _authService.Register(dto));
            Assert.That(ex?.Message, Does.Contain("one number"));
        }

        [Test]
        public void Register_PasswordNoSpecialChar_ThrowsException()
        {
            var dto = new RegisterDto { Username = "abcde1", Password = "Password1", Role = "Supplier" };
            var ex = Assert.ThrowsAsync<Exception>(async () => await _authService.Register(dto));
            Assert.That(ex?.Message, Does.Contain("special character"));
        }

        [Test]
        public async Task Register_ValidSupplier_Succeeds()
        {
            var dto = new RegisterDto { Username = "supplier1", Password = "Password1!", Role = "Supplier", Email = "test@supplier.com" };
            var token = await _authService.Register(dto);
            Assert.That(token, Is.Not.Null);
            Assert.That(_context.Users.Any(u => u.Username == "supplier1"), Is.True);
            Assert.That(_context.Suppliers.Any(s => s.ContactEmail == "test@supplier.com"), Is.True);
        }

        [Test]
        public async Task Register_DuplicateUsername_ThrowsException()
        {
            var dto = new RegisterDto { Username = "supplier2", Password = "Password1!", Role = "Supplier" };
            await _authService.Register(dto);
            var ex = Assert.ThrowsAsync<Exception>(async () => await _authService.Register(dto));
            Assert.That(ex?.Message, Does.Contain("already exists"));
        }
    }
}
