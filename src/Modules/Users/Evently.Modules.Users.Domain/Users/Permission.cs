namespace Evently.Modules.Users.Domain.Users;

public sealed class Permission
{
    public static readonly Permission GetUser = new("users:read");
    public static readonly Permission ModifyUser = new("users:update");
    public static readonly Permission GetEvents = new("events:read");
    public static readonly Permission SearchEvents = new("events:search");
    public static readonly Permission GetTicketTypes = new("ticket-types:read");
    public static readonly Permission GetCategories = new("categories:read");
    public static readonly Permission ModifyCategories = new("categories:update");
    public static readonly Permission GetCart = new("carts:read");
    public static readonly Permission AddToCart = new("carts:add");
    public static readonly Permission RemoveFromCart = new("carts:remove");
    public static readonly Permission GetOrders = new("orders:read");
    public static readonly Permission CreateOrder = new("orders:create");
    public static readonly Permission CancelOrder = new("orders:cancel");
    public static readonly Permission GetPayments = new("payments:read");
    public static readonly Permission GetTickets = new("tickets:read");
    public static readonly Permission TransferTicket = new("tickets:transfer");
    public static readonly Permission GetWaitingList = new("waiting-lists:read");
    public static readonly Permission JoinWaitingList = new("waiting-lists:join");
    public static readonly Permission LeaveWaitingList = new("waiting-lists:remove");

    /// <summary>
    /// Marks Evently staff. Organizer rights are not global permissions any more: they come from the
    /// person's role inside each organization (Events module).
    /// </summary>
    public static readonly Permission AdministerPlatform = new("platform:administer");

    public Permission(string code) => Code = code;
    
    private Permission() { }
    
    public string Code { get; private set; }
}