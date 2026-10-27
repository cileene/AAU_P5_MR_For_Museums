using System;
using qr;
using UnityEngine;

namespace core
{
    public static partial class EventSystem
    {
        /// <summary>
        /// A valid QR code came into view. The marker Transform is the live tracked pose and keeps updating while tracked.
        /// </summary>
        public static event Action<QrPayload, Transform> QrCodeScanned;
        public static void RaiseQrCodeScanned(QrPayload payload, Transform marker) => QrCodeScanned?.Invoke(payload, marker);
    }
}
