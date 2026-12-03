using Microsoft.AspNetCore.Mvc;
using Moq;
using OxideWebApi.Services;

namespace Testing
{

    public class UnitTestOxideDb
    {
        [Fact]
        public async Task TestChangeRoleAsync_SetOwnerRoleIfExitOtherRole_CorrectlyChangeRole()
        {
            var userGuid = Guid.NewGuid();
            var noteGuid = Guid.NewGuid();
            string _ownerRole = "owner";

            var mockService = new Mock<INotesService>();
            var noteController = new NotesController(mockService.Object);

            mockService.Setup(s => s.ChangeRoleAsync(userGuid, noteGuid, _ownerRole)).ReturnsAsync(true);

            var result = await noteController.ChangeRoleNoteUser(userGuid, noteGuid, _ownerRole);

            Assert.IsType<NoContentResult>(result);

            mockService.Verify(x => x.ChangeRoleAsync(userGuid, noteGuid, _ownerRole), Times.Once);
        }
    }
}
