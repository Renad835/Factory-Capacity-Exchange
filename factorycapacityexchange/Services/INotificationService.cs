namespace factorycapacityexchange.Services
{
    public interface INotificationService
    {
        void Stage(int recipientUserId, string title, string message);
    }
}
