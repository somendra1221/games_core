# Manifest.json Examples

## Minimal Setup (Core Only)

```json
{
    "dependencies": {
        "com.pfc.core": "https://github.com/YourOrg/PFC-Core-Packages.git?path=Packages/com.pfc.core#v1.0.0",
        "com.pfc.config": "https://github.com/YourOrg/PFC-Core-Packages.git?path=Packages/com.pfc.config#v1.0.0",
        "com.pfc.save": "https://github.com/YourOrg/PFC-Core-Packages.git?path=Packages/com.pfc.save#v1.0.0",

        "com.unity.ugui": "2.0.0",
        "com.unity.modules.ui": "1.0.0"
    }
}
```

## Analytics Setup

```json
{
    "dependencies": {
        "com.pfc.core": "https://github.com/YourOrg/PFC-Core-Packages.git?path=Packages/com.pfc.core#v1.0.0",
        "com.pfc.config": "https://github.com/YourOrg/PFC-Core-Packages.git?path=Packages/com.pfc.config#v1.0.0",
        "com.pfc.save": "https://github.com/YourOrg/PFC-Core-Packages.git?path=Packages/com.pfc.save#v1.0.0",
        "com.pfc.ugs.core": "https://github.com/YourOrg/PFC-Core-Packages.git?path=Packages/com.pfc.ugs.core#v1.0.0",
        "com.pfc.ugs.analytics": "https://github.com/YourOrg/PFC-Core-Packages.git?path=Packages/com.pfc.ugs.analytics#v1.0.0",

        "com.unity.services.core": "1.12.0",
        "com.unity.services.authentication": "3.3.0",
        "com.unity.services.analytics": "5.0.0"
    }
}
```

## Monetization Setup (Ads + Analytics)

```json
{
    "dependencies": {
        "com.pfc.core": "https://github.com/YourOrg/PFC-Core-Packages.git?path=Packages/com.pfc.core#v1.0.0",
        "com.pfc.config": "https://github.com/YourOrg/PFC-Core-Packages.git?path=Packages/com.pfc.config#v1.0.0",
        "com.pfc.save": "https://github.com/YourOrg/PFC-Core-Packages.git?path=Packages/com.pfc.save#v1.0.0",
        "com.pfc.ugs.core": "https://github.com/YourOrg/PFC-Core-Packages.git?path=Packages/com.pfc.ugs.core#v1.0.0",
        "com.pfc.ugs.analytics": "https://github.com/YourOrg/PFC-Core-Packages.git?path=Packages/com.pfc.ugs.analytics#v1.0.0",
        "com.pfc.ugs.remotecfg": "https://github.com/YourOrg/PFC-Core-Packages.git?path=Packages/com.pfc.ugs.remotecfg#v1.0.0",
        "com.pfc.ads.appodeal": "https://github.com/YourOrg/PFC-Core-Packages.git?path=Packages/com.pfc.ads.appodeal#v1.0.0",

        "com.unity.services.core": "1.12.0",
        "com.unity.services.authentication": "3.3.0",
        "com.unity.services.analytics": "5.0.0",
        "com.unity.remote-config": "4.0.0"
    }
}
```

## Full Production Setup

```json
{
    "dependencies": {
        "com.pfc.core": "https://github.com/YourOrg/PFC-Core-Packages.git?path=Packages/com.pfc.core#v1.0.0",
        "com.pfc.config": "https://github.com/YourOrg/PFC-Core-Packages.git?path=Packages/com.pfc.config#v1.0.0",
        "com.pfc.save": "https://github.com/YourOrg/PFC-Core-Packages.git?path=Packages/com.pfc.save#v1.0.0",
        "com.pfc.ugs.core": "https://github.com/YourOrg/PFC-Core-Packages.git?path=Packages/com.pfc.ugs.core#v1.0.0",
        "com.pfc.ugs.analytics": "https://github.com/YourOrg/PFC-Core-Packages.git?path=Packages/com.pfc.ugs.analytics#v1.0.0",
        "com.pfc.ugs.leaderboards": "https://github.com/YourOrg/PFC-Core-Packages.git?path=Packages/com.pfc.ugs.leaderboards#v1.0.0",
        "com.pfc.ugs.remotecfg": "https://github.com/YourOrg/PFC-Core-Packages.git?path=Packages/com.pfc.ugs.remotecfg#v1.0.0",
        "com.pfc.ads.appodeal": "https://github.com/YourOrg/PFC-Core-Packages.git?path=Packages/com.pfc.ads.appodeal#v1.0.0",
        "com.pfc.iap": "https://github.com/YourOrg/PFC-Core-Packages.git?path=Packages/com.pfc.iap#v1.0.0",
        "com.pfc.review": "https://github.com/YourOrg/PFC-Core-Packages.git?path=Packages/com.pfc.review#v1.0.0",
        "com.pfc.notifications": "https://github.com/YourOrg/PFC-Core-Packages.git?path=Packages/com.pfc.notifications#v1.0.0",
        "com.pfc.update": "https://github.com/YourOrg/PFC-Core-Packages.git?path=Packages/com.pfc.update#v1.0.0",
        "com.pfc.debug": "https://github.com/YourOrg/PFC-Core-Packages.git?path=Packages/com.pfc.debug#v1.0.0",

        "com.unity.services.core": "1.12.0",
        "com.unity.services.authentication": "3.3.0",
        "com.unity.services.analytics": "5.0.0",
        "com.unity.services.leaderboards": "2.0.0",
        "com.unity.remote-config": "4.0.0",
        "com.unity.purchasing": "4.9.3",
        "com.unity.mobile.notifications": "2.3.0"
    }
}
```

## Migration Setup (Existing Projects)

```json
{
    "dependencies": {
        "com.pfc.core": "https://github.com/YourOrg/PFC-Core-Packages.git?path=Packages/com.pfc.core#v1.0.0",
        "com.pfc.config": "https://github.com/YourOrg/PFC-Core-Packages.git?path=Packages/com.pfc.config#v1.0.0",
        "com.pfc.save": "https://github.com/YourOrg/PFC-Core-Packages.git?path=Packages/com.pfc.save#v1.0.0",
        "com.pfc.migration": "https://github.com/YourOrg/PFC-Core-Packages.git?path=Packages/com.pfc.migration#v1.0.0"
    }
}
```

## Local Development (Embedded Packages)

For development, you can embed packages directly:

```json
{
    "dependencies": {
        "com.pfc.core": "file:../../PFC-Core-Packages/Packages/com.pfc.core",
        "com.pfc.config": "file:../../PFC-Core-Packages/Packages/com.pfc.config",
        "com.pfc.save": "file:../../PFC-Core-Packages/Packages/com.pfc.save"
    }
}
```

## Scripting Defines

Add these to **Player Settings > Scripting Define Symbols**:

**Development:**
```
PFC_UGS;PFC_APPODEAL;PFC_IAP;PFC_REVIEW;PFC_NOTIFS;PFC_UPDATE;PFC_DEBUG
```

**Production:**
```
PFC_UGS;PFC_APPODEAL;PFC_IAP;PFC_REVIEW;PFC_NOTIFS;PFC_UPDATE
```

Note: Remove `PFC_DEBUG` for production builds.
