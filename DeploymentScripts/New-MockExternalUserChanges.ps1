#Requires -Version 7.0
<#
.SYNOPSIS
Creates three mock pending external user deletions in a local KITOS developer database.
.DESCRIPTION
Requires psql on PATH and a migrated PostgreSQL database. The target organization
must have a local administrator, an IT system usage, an IT contract, an organization
unit and a data processing registration, with an available role on each entity type.

Each run creates a fresh batch. Two users receive an administrative role and a
role on each of the four entity types. The third receives basic membership only.
The script creates SSO identities and pending deletions directly in PostgreSQL and
sets the local FK Organisation user connection flag for the review screen.
.PARAMETER OrganizationUuid
Target organization UUID. When omitted, uses the organization marked as default
(Fælles Kommune in a freshly seeded developer database).
.PARAMETER KitosConnectionString
PostgreSQL connection string. Defaults to ConnectionStrings__KitosContext or,
when unset, ConnectionStrings.KitosContext in Presentation.Web/appsettings.json.
.EXAMPLE
./DeploymentScripts/New-MockExternalUserChanges.ps1
#>
[CmdletBinding()]
param(
    [Nullable[guid]]$OrganizationUuid,
    [string]$KitosConnectionString = $env:ConnectionStrings__KitosContext
)

$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot 'DbMigrations.ps1')

function Get-LocalPostgresConnectionParts([string]$ConnectionString) {
    if ([string]::IsNullOrWhiteSpace($ConnectionString)) {
        $settingsPath = Join-Path $PSScriptRoot '../Presentation.Web/appsettings.json'
        $ConnectionString = (Get-Content -LiteralPath $settingsPath -Raw | ConvertFrom-Json).ConnectionStrings.KitosContext
    }

    $parts = ConvertTo-PostgresConnectionParts $ConnectionString
    if ($parts.Host -notin @('localhost', '127.0.0.1', '::1') -or
        !$parts.Database -or $parts.Database -match '=|^postgres(?:ql)?://' -or !$parts.Username) {
        throw 'Supply a local PostgreSQL connection string with a host, database name and username.'
    }
    return $parts
}

function Invoke-MockExternalUserChangeSeed([hashtable]$ConnectionParts, [Nullable[guid]]$TargetOrganizationUuid) {
    $psqlPath = Get-PostgresCliPath
    $postgresCliEnvironment = Set-PostgresCliEnvironment -parts $ConnectionParts
    try {
        Get-MockExternalUserChangeSql |
            & $psqlPath -X -w -h $ConnectionParts.Host -p $ConnectionParts.Port -U $ConnectionParts.Username `
                -d $ConnectionParts.Database -v ON_ERROR_STOP=1 -v "organization_uuid=$TargetOrganizationUuid" -f -
        if ($LASTEXITCODE -ne 0) {
            throw "Mock external user change seed failed (psql exit code $LASTEXITCODE)."
        }
    } finally {
        Restore-PostgresCliEnvironment -state $postgresCliEnvironment
    }
}

function Get-MockExternalUserChangeSql {
    @'
BEGIN;
SELECT set_config('kitos.mock_organization_uuid', :'organization_uuid', true) AS target_organization \gset

CREATE TEMP TABLE mock_external_user_changes (
    email text NOT NULL,
    user_uuid uuid NOT NULL,
    external_user_uuid uuid NOT NULL,
    change_uuid uuid NOT NULL,
    access_description text NOT NULL
);

DO $seed$
DECLARE
    membership_role constant integer := 0;
    local_admin_role constant integer := 1;
    system_module_admin_role constant integer := 4;
    contract_module_admin_role constant integer := 5;
    deleted_change_type constant integer := 1;
    pending_status constant integer := 0;
    target_organization_uuid uuid := NULLIF(current_setting('kitos.mock_organization_uuid'), '')::uuid;
    target_organization_id integer;
    local_admin_id integer;
    test_user_id integer;
    test_user_uuid uuid;
    external_user_uuid uuid;
    change_uuid uuid;
    entity_id integer;
    role_id integer;
    fixture record;
    role_source record;
    batch_id uuid := gen_random_uuid();
    seeded_at timestamp := timezone('UTC', now());
    test_email text;
BEGIN
    IF target_organization_uuid IS NULL THEN
        BEGIN
            SELECT "Id", "Uuid" INTO STRICT target_organization_id, target_organization_uuid
            FROM dbo."Organization" WHERE "IsDefaultOrganization" IS TRUE;
        EXCEPTION
            WHEN no_data_found THEN
                RAISE EXCEPTION 'No default organization was found. Pass -OrganizationUuid to select one.';
            WHEN too_many_rows THEN
                RAISE EXCEPTION 'Multiple default organizations were found. Pass -OrganizationUuid to select one.';
        END;
    ELSE
        SELECT "Id" INTO target_organization_id
        FROM dbo."Organization" WHERE "Uuid" = target_organization_uuid;
        IF NOT FOUND THEN
            RAISE EXCEPTION 'Organization % was not found', target_organization_uuid;
        END IF;
    END IF;

    SELECT r."UserId" INTO local_admin_id
    FROM dbo."OrganizationRights" r
    JOIN dbo."User" u ON u."Id" = r."UserId"
    WHERE r."OrganizationId" = target_organization_id AND r."Role" = local_admin_role AND NOT u."Deleted"
    ORDER BY r."UserId" LIMIT 1;
    IF NOT FOUND THEN
        RAISE EXCEPTION 'Organization % has no active local administrator', target_organization_uuid;
    END IF;

    -- The developer review screen is visible when the local connection flag is set.
    UPDATE dbo."Organization"
    SET "FkOrgUsersConnected" = true, "FkOrgUsersConnectedAt" = seeded_at,
        "FkOrgUsersConnectedByUserId" = local_admin_id
    WHERE "Id" = target_organization_id AND NOT "FkOrgUsersConnected";

    FOR fixture IN SELECT * FROM (VALUES
        ('01', 'With Roles One', system_module_admin_role, 'System module admin and four entity roles'),
        ('02', 'With Roles Two', contract_module_admin_role, 'Contract module admin and four entity roles'),
        ('03', 'Membership Only', NULL, 'Basic membership only')
    ) AS fixtures(suffix, surname, administrative_role, access_description)
    LOOP
        test_user_uuid := gen_random_uuid();
        external_user_uuid := gen_random_uuid();
        change_uuid := gen_random_uuid();
        test_email := 'fk-change-mock-' || fixture.suffix || '-' || batch_id || '@example.invalid';

        INSERT INTO dbo."User"
            ("Uuid", "Name", "LastName", "Email", "Password", "Salt", "Deleted", "HasApiAccess",
             "HasStakeHolderAccess", "FailedAttempts", "IsGlobalAdmin", "IsSystemIntegrator",
             "LastChanged", "CreatedAt", "ObjectOwnerId", "LastChangedByUserId")
        VALUES
            (test_user_uuid, 'FK Change Mock', fixture.surname, test_email,
             gen_random_uuid()::text, gen_random_uuid()::text, false, false, false, 0, false, false,
             seeded_at, seeded_at, local_admin_id, local_admin_id)
        RETURNING "Id" INTO test_user_id;

        INSERT INTO dbo."SsoUserIdentities" ("ExternalUuid", "User_Id")
        VALUES (external_user_uuid, test_user_id);

        INSERT INTO dbo."OrganizationRights"
            ("UserId", "Role", "OrganizationId", "ObjectOwnerId", "LastChanged", "LastChangedByUserId")
        SELECT test_user_id, assigned_role, target_organization_id, local_admin_id, seeded_at, local_admin_id
        FROM (VALUES (membership_role), (fixture.administrative_role)) AS assignments(assigned_role)
        WHERE assigned_role IS NOT NULL;

        IF fixture.administrative_role IS NOT NULL THEN
            FOR role_source IN SELECT * FROM (VALUES
                ('ItSystemUsage', 'ItSystemRoles', 'LocalItSystemRoles', 'ItSystemRights'),
                ('ItContract', 'ItContractRoles', 'LocalItContractRoles', 'ItContractRights'),
                ('OrganizationUnit', 'OrganizationUnitRoles', 'LocalOrganizationUnitRoles', 'OrganizationUnitRights'),
                ('DataProcessingRegistrations', 'DataProcessingRegistrationRoles', 'LocalDataProcessingRegistrationRoles', 'DataProcessingRegistrationRights')
            ) AS sources(entity_table, role_table, local_role_table, right_table)
            LOOP
                EXECUTE format('SELECT "Id" FROM dbo.%I WHERE "OrganizationId" = $1 ORDER BY "Id" LIMIT 1',
                    role_source.entity_table)
                    INTO entity_id USING target_organization_id;
                IF entity_id IS NULL THEN
                    RAISE EXCEPTION 'Organization % has no entity in %', target_organization_uuid, role_source.entity_table;
                END IF;

                EXECUTE format('SELECT r."Id" FROM dbo.%I r WHERE r."IsEnabled" AND
                    (r."IsObligatory" OR EXISTS (
                        SELECT 1 FROM dbo.%I l WHERE l."OrganizationId" = $1 AND l."OptionId" = r."Id" AND l."IsActive"))
                    ORDER BY r."Priority", r."Id" LIMIT 1', role_source.role_table, role_source.local_role_table)
                    INTO role_id USING target_organization_id;
                IF role_id IS NULL THEN
                    RAISE EXCEPTION 'Organization % has no available role in %', target_organization_uuid, role_source.role_table;
                END IF;

                EXECUTE format('INSERT INTO dbo.%I
                    ("UserId", "RoleId", "ObjectId", "ObjectOwnerId", "LastChanged", "LastChangedByUserId")
                    VALUES ($1, $2, $3, $4, $5, $4)', role_source.right_table)
                    USING test_user_id, role_id, entity_id, local_admin_id, seeded_at;
            END LOOP;
        END IF;

        INSERT INTO dbo."ExternalUserChanges"
            ("Uuid", "ExternalMessageId", "OrganizationId", "ExternalUserUuid", "UserId", "ChangeType",
             "Status", "OccurredAt", "ReceivedAt", "Version")
        VALUES
            (change_uuid, 'fk-change-mock-' || fixture.suffix || '-' || batch_id, target_organization_id,
             external_user_uuid, test_user_id, deleted_change_type, pending_status, seeded_at, seeded_at, gen_random_uuid());

        INSERT INTO mock_external_user_changes
        VALUES (test_email, test_user_uuid, external_user_uuid, change_uuid, fixture.access_description);
    END LOOP;
END
$seed$;
COMMIT;

SELECT email, user_uuid, external_user_uuid, change_uuid, access_description
FROM mock_external_user_changes ORDER BY email;
'@
}

$connectionParts = Get-LocalPostgresConnectionParts -ConnectionString $KitosConnectionString
Invoke-MockExternalUserChangeSeed -ConnectionParts $connectionParts -TargetOrganizationUuid $OrganizationUuid
