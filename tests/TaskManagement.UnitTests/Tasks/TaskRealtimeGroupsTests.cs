using TaskManagement.Application.Tasks;

namespace TaskManagement.UnitTests.Tasks;

public class TaskRealtimeGroupsTests
{
    [Fact]
    public void ForUser_uses_user_prefix_and_guid_format()
    {
        var userId = Guid.Parse("aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee");

        Assert.Equal("user:aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee", TaskRealtimeGroups.ForUser(userId));
        Assert.Equal("role:Admin", TaskRealtimeGroups.Admins);
    }
}
