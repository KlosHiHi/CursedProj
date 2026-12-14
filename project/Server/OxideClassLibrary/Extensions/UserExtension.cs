using OxideClassLibrary.DTOs;
using OxideClassLibrary.Models;

namespace OxideClassLibrary.Extensions
{
    public static class UserExtension
    {
        extension(User user)
        {
            public UserData? ToData()
                => user is null ? null : new()
                {
                    UserId = user.UserId,
                    Login = user.Login,

                    Email = user.Email,
                    LastActiveTime = user.LastActiveTime,
                    CreateTime = user.CreateTime,

                    IsVerify = user.IsVerify,
                };

            public UserDto? ToDto()
                => user is null ? null : new()
                {
                    UserId = user.UserId,
                    Login = user.Login,

                    Email = user.Email,
                    CreateTime = user.CreateTime,

                    UserCategories = [],
                    NotesCount = 0,

                    IsVerify = user.IsVerify,
                };
        }

        extension(IEnumerable<User> users)
        {
            public IEnumerable<UserData?> ToDatas()
                => users.Select(ToData);

            public IEnumerable<UserDto?> ToDtos()
                => users.Select(ToDto);
        }
    }
}
