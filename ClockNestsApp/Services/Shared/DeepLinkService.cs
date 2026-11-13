//using System;
//using System.Collections.Generic;
//using System.Text;

//namespace ClockNestsApp.Services.Shared
//{
//    public class DeepLinkService
//    {
//        public event Action<Uri>? LinkReceived;

//        private Uri? _pendingUri;

//        public void HandleLink(Uri? uri)
//        {
//            if (uri == null)
//                return;

//            _pendingUri = uri;
//            LinkReceived?.Invoke(uri);
//        }

//        public Uri? ConsumePendingLink()
//        {
//            var uri = _pendingUri;
//            _pendingUri = null;
//            return uri;
//        }
//    }
//}
