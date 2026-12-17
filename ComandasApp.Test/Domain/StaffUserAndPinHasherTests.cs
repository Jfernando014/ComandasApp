using ComandasApp.Domain.Common.Exceptions;
using ComandasApp.Domain.Entities;
using ComandasApp.Domain.Security;

namespace ComandasApp.Test.Domain
{
    public class StaffUserAndPinHasherTests
    {
        [Fact]
        public void PinHasher_HashesWithUniqueSaltAndVerifiesCorrectly()
        {
            var (hash1, salt1) = PinHasher.HashPin("1234");
            var (hash2, salt2) = PinHasher.HashPin("1234");

            Assert.NotEqual(salt1, salt2);
            Assert.NotEqual(hash1, hash2);
            Assert.True(PinHasher.VerifyPin("1234", hash1, salt1));
            Assert.True(PinHasher.VerifyPin("1234", hash2, salt2));
            Assert.False(PinHasher.VerifyPin("9999", hash1, salt1));
        }

        [Theory]
        [InlineData("")]
        [InlineData("123")]
        [InlineData("1234567")]
        [InlineData("12a4")]
        public void PinHasher_InvalidPinFormat_ThrowsDomainException(string invalidPin)
        {
            Assert.Throws<DomainException>(() => PinHasher.HashPin(invalidPin));
        }

        [Fact]
        public void StaffUser_LifecycleOperations_WorkAsExpected()
        {
            var user = StaffUser.Create("María López", StaffRole.Waiter, "4567");

            Assert.Equal("María López", user.Name);
            Assert.Equal(StaffRole.Waiter, user.Role);
            Assert.True(user.IsActive);
            Assert.True(user.VerifyPin("4567"));
            Assert.False(user.VerifyPin("0000"));

            user.UpdatePin("98765");
            Assert.False(user.VerifyPin("4567"));
            Assert.True(user.VerifyPin("98765"));

            user.UpdateDetails("María Admin", StaffRole.Admin);
            Assert.Equal("María Admin", user.Name);
            Assert.Equal(StaffRole.Admin, user.Role);

            user.ToggleActive();
            Assert.False(user.IsActive);
        }

        [Fact]
        public void StaffUser_EmptyName_ThrowsDomainException()
        {
            Assert.Throws<DomainException>(() => StaffUser.Create("   ", StaffRole.Kitchen, "2222"));
        }
    }
}
