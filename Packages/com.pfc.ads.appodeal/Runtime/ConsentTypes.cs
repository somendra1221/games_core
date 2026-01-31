namespace PFC.Ads
{
    /// <summary>
    /// User consent status for personalized advertising.
    /// </summary>
    public enum ConsentStatus
    {
        /// <summary>Consent has not been determined yet.</summary>
        Unknown,

        /// <summary>User consented to personalized ads.</summary>
        Personalized,

        /// <summary>User declined personalized ads, show non-personalized only.</summary>
        NonPersonalized
    }

    /// <summary>
    /// iOS App Tracking Transparency authorization status.
    /// </summary>
    public enum TrackingAuthorizationStatus
    {
        /// <summary>User hasn't been asked yet.</summary>
        NotDetermined,

        /// <summary>Tracking is restricted at device level (parental controls, etc.).</summary>
        Restricted,

        /// <summary>User denied tracking permission.</summary>
        Denied,

        /// <summary>User authorized tracking.</summary>
        Authorized
    }
}
