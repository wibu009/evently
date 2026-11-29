using Evently.Modules.Users.Domain.Users;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Evently.Modules.Users.Infrastructure.Users;

internal sealed class PermissionConfiguration : IEntityTypeConfiguration<Permission>
{
    public void Configure(EntityTypeBuilder<Permission> builder)
    {
        builder.ToTable("permissions");
        
        builder.HasKey(p => p.Code);

        builder.Property(p => p.Code).HasMaxLength(100);
        
        builder.HasData(
            Permission.GetUser,
            Permission.ModifyUser,
            Permission.GetEvents,
            Permission.SearchEvents,
            Permission.GetTicketTypes,
            Permission.GetCategories,
            Permission.ModifyCategories,
            Permission.GetCart,
            Permission.AddToCart,
            Permission.RemoveFromCart,
            Permission.GetOrders,
            Permission.CreateOrder,
            Permission.CancelOrder,
            Permission.GetPayments,
            Permission.GetTickets,
            Permission.TransferTicket,
            Permission.GetWaitingList,
            Permission.JoinWaitingList,
            Permission.LeaveWaitingList,
            Permission.AdministerPlatform);
        
        builder
            .HasMany<Role>()
            .WithMany()
            .UsingEntity(joinBuilder =>
            {
                joinBuilder.ToTable("role_permissions");

                joinBuilder.HasData(
                    // Member permissions
                    CreateRolePermission(Role.Member, Permission.GetUser),
                    CreateRolePermission(Role.Member, Permission.ModifyUser),
                    CreateRolePermission(Role.Member, Permission.SearchEvents),
                    CreateRolePermission(Role.Member, Permission.GetCategories),
                    CreateRolePermission(Role.Member, Permission.GetTicketTypes),
                    CreateRolePermission(Role.Member, Permission.GetCart),
                    CreateRolePermission(Role.Member, Permission.AddToCart),
                    CreateRolePermission(Role.Member, Permission.RemoveFromCart),
                    CreateRolePermission(Role.Member, Permission.GetEvents),
                    CreateRolePermission(Role.Member, Permission.GetOrders),
                    CreateRolePermission(Role.Member, Permission.CreateOrder),
                    CreateRolePermission(Role.Member, Permission.CancelOrder),
                    CreateRolePermission(Role.Member, Permission.GetPayments),
                    CreateRolePermission(Role.Member, Permission.GetTickets),
                    CreateRolePermission(Role.Member, Permission.TransferTicket),
                    CreateRolePermission(Role.Member, Permission.GetWaitingList),
                    CreateRolePermission(Role.Member, Permission.JoinWaitingList),
                    CreateRolePermission(Role.Member, Permission.LeaveWaitingList),
                    // Administrator = Evently staff (Console only). No shopping permissions: staff accounts
                    // cannot buy, hold or transfer tickets, and organizer rights come from organizations.
                    CreateRolePermission(Role.Administrator, Permission.AdministerPlatform),
                    CreateRolePermission(Role.Administrator, Permission.GetUser),
                    CreateRolePermission(Role.Administrator, Permission.ModifyUser),
                    CreateRolePermission(Role.Administrator, Permission.GetEvents),
                    CreateRolePermission(Role.Administrator, Permission.SearchEvents),
                    CreateRolePermission(Role.Administrator, Permission.GetTicketTypes),
                    CreateRolePermission(Role.Administrator, Permission.GetCategories),
                    CreateRolePermission(Role.Administrator, Permission.ModifyCategories),
                    CreateRolePermission(Role.Administrator, Permission.GetPayments));
            });
    }
    
    private static object CreateRolePermission(Role role, Permission permission)
    {
        return new
        {
            RoleName = role.Name,
            PermissionCode = permission.Code
        };
    }
}
