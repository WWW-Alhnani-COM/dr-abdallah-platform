# Render deployment: Google OAuth and forwarded headers

Render terminates public HTTPS at its edge proxy and forwards requests to the web service over HTTP. The application must restore the original request scheme from `X-Forwarded-Proto` before the Google authentication handler builds its callback URL.

Without forwarded-header processing, ASP.NET Core can generate:

```text
http://dr-abdallah-api.onrender.com/signin-google
```

Google OAuth requires the registered HTTPS callback:

```text
https://dr-abdallah-api.onrender.com/signin-google
```

## Render backend environment

In the **dr-abdallah-api** web service, add this environment variable:

| Key | Value |
| --- | --- |
| `ASPNETCORE_FORWARDEDHEADERS_ENABLED` | `true` |

Save the change and redeploy the backend. ASP.NET Core's hosting integration enables forwarded processing for `X-Forwarded-For` and `X-Forwarded-Proto` and inserts the middleware early in the pipeline, before authentication.

## Security note

ASP.NET Core documents this cloud-environment switch as a convenience for deployments where proxy addresses can change. It relaxes the default trusted-proxy allowlist. Use it only when the service is deployed behind the managed Render edge proxy and understand that forwarded headers must only be trusted from that proxy boundary. Do not independently clear `KnownProxies` or `KnownNetworks` in application code as a generic fix. If the deployment topology later permits direct access to the application process or adds other proxies, replace this convenience setting with an explicit, verified trusted-proxy configuration.

References:
- [Render: Web services and TLS termination](https://render.com/tutorials/web-service-vs-static-site/web-services)
- [Microsoft: Forwarded headers and unknown proxies](https://learn.microsoft.com/en-us/aspnet/core/breaking-changes/8/forwarded-headers-unknown-proxies)
- [Microsoft: Configure ASP.NET Core behind proxies](https://learn.microsoft.com/en-us/aspnet/core/host-and-deploy/proxy-load-balancer)

## Verification

1. Start Google sign-in from the deployed frontend.
2. On Google's error/details page or in the authorization request, inspect `redirect_uri`.
3. Confirm it is exactly `https://dr-abdallah-api.onrender.com/signin-google`.
4. Complete sign-in and confirm the callback reaches `/api/v1/auth/google/callback` and returns to the frontend.
