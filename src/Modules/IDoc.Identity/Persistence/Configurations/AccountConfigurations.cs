using IDoc.BuildingBlocks.Domain;
using IDoc.BuildingBlocks.Persistence;
using IDoc.Identity.Domain.Accounts;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace IDoc.Identity.Persistence.Configurations;



internal sealed class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> builder)
    {
        builder.ToTable("users", table =>
        {
            table.HasEnumCheck<User, UserStatus>("status");
            table.HasEnumCheck<User, Locale>("preferred_locale");
            table.HasCheckConstraint("ck_users_failed_login_count", "failed_login_count >= 0");
        });

        builder.Property(user => user.Status).HasSnakeCaseEnum();
        builder.Property(user => user.PreferredLocale).HasSnakeCaseEnum();

        builder.HasMany(user => user.Contacts)
            .WithOne()
            .HasForeignKey(contact => contact.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(user => user.PasswordCredential)
            .WithOne()
            .HasForeignKey<PasswordCredential>(credential => credential.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(user => user.ExternalLogins)
            .WithOne()
            .HasForeignKey(login => login.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(user => user.MfaFactors)
            .WithOne()
            .HasForeignKey(factor => factor.UserId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

internal sealed class UserContactConfiguration : IEntityTypeConfiguration<UserContact>
{
    public void Configure(EntityTypeBuilder<UserContact> builder)
    {
        builder.ToTable("user_contacts", table =>
        {
            table.HasEnumCheck<UserContact, ContactChannel>("channel");
            table.HasCheckConstraint("ck_user_contacts_value_length", "char_length(value) BETWEEN 3 AND 320");
        });

        builder.Property(contact => contact.Channel).HasSnakeCaseEnum();
        builder.Property(contact => contact.Value).HasColumnType("citext");

        builder.HasIndex(contact => new { contact.Channel, contact.Value })
            .IsUnique();

        builder.HasIndex(contact => new { contact.UserId, contact.Channel })
            .IsUnique()
            .HasFilter("is_primary")
            .HasDatabaseName("ux_user_contacts_one_primary_per_channel");
    }
}

internal sealed class PasswordCredentialConfiguration : IEntityTypeConfiguration<PasswordCredential>
{
    public void Configure(EntityTypeBuilder<PasswordCredential> builder)
    {
        builder.ToTable("password_credentials");
        builder.HasKey(credential => credential.UserId);
        builder.Property(credential => credential.HashAlgorithm).HasMaxLength(50);
    }
}

internal sealed class ExternalLoginConfiguration : IEntityTypeConfiguration<ExternalLogin>
{
    public void Configure(EntityTypeBuilder<ExternalLogin> builder)
    {
        builder.ToTable("external_logins");
        builder.Property(login => login.Provider).HasMaxLength(50);
        builder.Property(login => login.ProviderSubject).HasMaxLength(255);

        builder.HasIndex(login => new { login.Provider, login.ProviderSubject }).IsUnique();
        builder.HasIndex(login => new { login.UserId, login.Provider }).IsUnique();
    }
}

internal sealed class MfaFactorConfiguration : IEntityTypeConfiguration<MfaFactor>
{
    public void Configure(EntityTypeBuilder<MfaFactor> builder)
    {
        builder.ToTable("mfa_factors", table =>
        {
            table.HasEnumCheck<MfaFactor, MfaFactorType>("type");
            table.HasCheckConstraint(
                "ck_mfa_factors_totp_secret",
                "type <> 'totp' OR secret_encrypted IS NOT NULL");
        });

        builder.Property(factor => factor.Type).HasSnakeCaseEnum();
        builder.HasIndex(factor => new { factor.UserId, factor.Type }).IsUnique();
    }
}

internal sealed class VerificationCodeConfiguration : IEntityTypeConfiguration<VerificationCode>
{
    public void Configure(EntityTypeBuilder<VerificationCode> builder)
    {
        builder.ToTable("verification_codes", table =>
        {
            table.HasEnumCheck<VerificationCode, VerificationPurpose>("purpose");
            table.HasCheckConstraint("ck_verification_codes_attempt_count", "attempt_count >= 0");
            table.HasCheckConstraint("ck_verification_codes_expiry", "expires_at > created_at");
        });

        builder.Property(code => code.Purpose).HasSnakeCaseEnum();

        builder.HasOne<UserContact>()
            .WithMany()
            .HasForeignKey(code => code.ContactId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(code => new { code.ContactId, code.Purpose })
            .HasFilter("consumed_at IS NULL")
            .HasDatabaseName("ix_verification_codes_open");
    }
}

internal sealed class SessionConfiguration : IEntityTypeConfiguration<Session>
{
    public void Configure(EntityTypeBuilder<Session> builder)
    {
        builder.ToTable("sessions", table =>
            table.HasCheckConstraint(
                "ck_sessions_not_self_impersonation",
                "impersonator_user_id IS NULL OR impersonator_user_id <> user_id"));

        builder.Property(session => session.ClientApp).HasMaxLength(50);
        builder.Property(session => session.UserAgent).HasMaxLength(500);

        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(session => session.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(session => session.ImpersonatorUserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasMany(session => session.RefreshTokens)
            .WithOne()
            .HasForeignKey(token => token.SessionId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(session => session.UserId)
            .HasFilter("revoked_at IS NULL")
            .HasDatabaseName("ix_sessions_active_by_user");
    }
}

internal sealed class RefreshTokenConfiguration : IEntityTypeConfiguration<RefreshToken>
{
    public void Configure(EntityTypeBuilder<RefreshToken> builder)
    {
        builder.ToTable("refresh_tokens", table =>
            table.HasCheckConstraint("ck_refresh_tokens_expiry", "expires_at > created_at"));

        builder.HasIndex(token => token.TokenHash).IsUnique();

        builder.HasOne<RefreshToken>()
            .WithOne()
            .HasForeignKey<RefreshToken>(token => token.ReplacedById)
            .OnDelete(DeleteBehavior.SetNull);
    }
}
