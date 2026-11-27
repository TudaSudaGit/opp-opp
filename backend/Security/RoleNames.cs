using bugtracker.Enums;

namespace bugtracker.Security;

public static class RoleNames
{
    public const string Tester = nameof(Role.Tester);

    public const string Developer = nameof(Role.Developer);

    public const string TeamLead = nameof(Role.TeamLead);

    public const string DeveloperOrTeamLead = Developer + "," + TeamLead;
}