using System.Text;
using System.Text.RegularExpressions;

namespace EternalGalaxy.Server;

internal sealed record OrganizationDraft(string? Name, string? Specialization, string? RegistrationAddress);

internal sealed record OrganizationMemberSnapshot(Guid AccountId, string Role, DateTimeOffset JoinedAt);

internal sealed record OrganizationSnapshot(
    Guid Id,
    string Name,
    string Specialization,
    string RegistrationAddress,
    Guid FounderAccountId,
    DateTimeOffset CreatedAt,
    long Revision,
    OrganizationMemberSnapshot[] Members);

internal sealed class OrganizationRecord
{
    public Guid Id { get; set; }
    public string Name { get; set; } = "";
    public string NameKey { get; set; } = "";
    public string Specialization { get; set; } = "";
    public string RegistrationAddress { get; set; } = "";
    public Guid FounderAccountId { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public long Revision { get; set; }
    public List<OrganizationMemberSnapshot> Members { get; set; } = [];
}

internal static class CorporateSystem
{
    private static readonly HashSet<string> Specializations = new(StringComparer.Ordinal)
    {
        "trading", "industrial", "transport", "construction",
        "mining", "shipbuilding", "science", "military"
    };

    internal static (OrganizationRecord? Organization, string? Error) Create(
        List<OrganizationRecord> organizations, Guid founderAccountId,
        OrganizationDraft draft, DateTimeOffset now)
    {
        if (!TryNormalizeName(draft.Name, out string name, out string nameKey))
            return (null, "invalid-name");

        string specialization = draft.Specialization?.Trim().ToLowerInvariant() ?? "";
        if (!Specializations.Contains(specialization))
            return (null, "invalid-specialization");

        string address = draft.RegistrationAddress?.Trim() ?? "";
        if (address.Length is < 2 or > 120 || address.Any(char.IsControl))
            return (null, "invalid-registration-address");

        if (organizations.Any(x => x.NameKey == nameKey))
            return (null, "organization-name-taken");

        var organization = new OrganizationRecord
        {
            Id = Guid.NewGuid(),
            Name = name,
            NameKey = nameKey,
            Specialization = specialization,
            RegistrationAddress = address,
            FounderAccountId = founderAccountId,
            CreatedAt = now,
            Revision = 1,
            Members =
            [
                new OrganizationMemberSnapshot(founderAccountId, "owner", now)
            ]
        };
        organizations.Add(organization);
        return (organization, null);
    }

    internal static OrganizationSnapshot Snapshot(OrganizationRecord organization) => new(
        organization.Id, organization.Name, organization.Specialization,
        organization.RegistrationAddress, organization.FounderAccountId,
        organization.CreatedAt, organization.Revision, organization.Members.ToArray());

    private static bool TryNormalizeName(string? input, out string name, out string key)
    {
        name = key = "";
        if (input is null || input.Length > 96)
            return false;
        try
        {
            name = input.Trim().Normalize(NormalizationForm.FormC);
        }
        catch (ArgumentException)
        {
            return false;
        }

        if (name.Length is < 3 or > 48 || name[0] == '-' || name[^1] == '-')
            return false;
        if (name.Any(c => !char.IsLetterOrDigit(c) && c is not ' ' and not '-' and not '.' and not '\'' and not '’'))
            return false;
        if (name.Contains("  ", StringComparison.Ordinal))
            return false;

        key = name.ToUpperInvariant().Normalize(NormalizationForm.FormC);
        return true;
    }
}
