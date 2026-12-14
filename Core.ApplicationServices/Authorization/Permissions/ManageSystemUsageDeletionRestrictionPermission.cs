namespace Core.ApplicationServices.Authorization.Permissions;

public sealed class ManageSystemUsageDeletionRestrictionPermission(int organizationId) : Permission
{
    public int OrganizationId { get; } = organizationId;

    public override bool Accept(IPermissionVisitor permissionVisitor) => permissionVisitor.Visit(this);
}
