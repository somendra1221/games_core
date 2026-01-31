namespace PFC.Core.Bootstrap
{
    /// <summary>
    /// Bootstrap initialization phases.
    /// </summary>
    public enum BootstrapPhase
    {
        /// <summary>Bootstrap has not started.</summary>
        NotStarted = 0,

        /// <summary>Loading configuration.</summary>
        Config = 10,

        /// <summary>Initializing UGS Core and Authentication.</summary>
        UGSCore = 20,

        /// <summary>Initializing Analytics.</summary>
        Analytics = 30,

        /// <summary>Fetching Remote Config.</summary>
        RemoteConfig = 40,

        /// <summary>Initializing Ads.</summary>
        Ads = 50,

        /// <summary>Initializing optional services (Review, Notifications, IAP, Update).</summary>
        Optional = 60,

        /// <summary>Initializing Debug tools.</summary>
        Debug = 70,

        /// <summary>All services initialized successfully.</summary>
        Complete = 100,

        /// <summary>Bootstrap failed.</summary>
        Failed = -1
    }
}
