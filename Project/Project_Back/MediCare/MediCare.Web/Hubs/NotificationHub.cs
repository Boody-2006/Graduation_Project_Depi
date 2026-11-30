using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace MediCare.Web.Hubs
{
    [Authorize]
    public class NotificationHub : Hub
    {
    }
}