using Android.App;
using Android.Content;
using AndroidX.Core.App;
using ClockNestsApp.Common;
using Plugin.Firebase.CloudMessaging;
using Plugin.Firebase.CloudMessaging.Platforms.Android.Extensions;

namespace ClockNestsApp
{
    public static class ClockNestNotification
    {
        // UI settings: change these later
        const string ChannelId = "default";   // same as your backend
        const string Color = "#2563EB";

        public static void Setup(Context context)
        {
            var manager = (NotificationManager)context.GetSystemService(Context.NotificationService)!;

            if (OperatingSystem.IsAndroidVersionAtLeast(26))
            {
                manager.CreateNotificationChannel(new NotificationChannel(
                    ChannelId, "ClockNest Notifications", NotificationImportance.High));
            }

            FirebaseCloudMessagingImplementation.ChannelId = ChannelId;
            FirebaseCloudMessagingImplementation.ShowLocalNotificationAction =
                notification => Show(context, manager, notification);
        }

        static void Show(Context context, NotificationManager manager, FCMNotification notification)
        {
            var lines = (notification.Body ?? "").Split('\n');
            if (lines.Length > 1)
                lines[1] = Helper.ConvertUtcToLocalTime(lines[1].Trim());
            var body = string.Join("\n", lines);

            var id = Math.Abs(Environment.TickCount);
            var intent = context.PackageManager!.GetLaunchIntentForPackage(context.PackageName!)!;
            intent.PutExtra(FirebaseCloudMessagingImplementation.IntentKeyFCMNotification,
                            notification.ToBundle());
            intent.SetFlags(ActivityFlags.SingleTop | ActivityFlags.ClearTop);
            var tap = PendingIntent.GetActivity(context, id, intent,
                PendingIntentFlags.Immutable | PendingIntentFlags.UpdateCurrent);

            var style = new NotificationCompat.BigTextStyle();
            style.BigText(body);

            var builder = new NotificationCompat.Builder(context, ChannelId);
            builder.SetSmallIcon(Resource.Drawable.ic_notification);
            builder.SetColor(Android.Graphics.Color.ParseColor(Color).ToArgb());
            builder.SetContentTitle(notification.Title);
            builder.SetContentText(body);
            builder.SetStyle(style);
            builder.SetPriority(NotificationCompat.PriorityHigh);
            builder.SetContentIntent(tap);
            builder.SetAutoCancel(true);

            manager.Notify(id, builder.Build()!);
        }
    }
}