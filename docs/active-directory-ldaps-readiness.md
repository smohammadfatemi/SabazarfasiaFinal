# Active Directory LDAPS readiness

The portal deliberately refuses clear-text LDAP. Active Directory sign-in is available only when all of the following are true:

- `ActiveDirectory:Enabled=true`
- `ActiveDirectory:UseSsl=true`
- The domain controller accepts LDAPS on the configured port (normally TCP 636).
- The domain controller presents a valid certificate with the Server Authentication EKU, a matching DNS SAN, a private key, and a chain trusted by the Portal server.
- The Portal server can resolve and reach the domain controller.
- The matching Portal user and at least one active company membership have already been provisioned.

Example configuration (do not enable until the TLS test succeeds):

```json
{
  "ActiveDirectory": {
    "Enabled": false,
    "Server": "DC.saba.local",
    "Port": 636,
    "UseSsl": true,
    "BaseDn": "DC=saba,DC=local",
    "UserPrincipalSuffix": "saba.local"
  }
}
```

For IIS, the equivalent environment-variable names are:

- `ActiveDirectory__Enabled`
- `ActiveDirectory__Server`
- `ActiveDirectory__Port`
- `ActiveDirectory__UseSsl`
- `ActiveDirectory__BaseDn`
- `ActiveDirectory__UserPrincipalSuffix`

## Portal-side validation

From the Portal server, validate DNS and TCP 636, then complete a normal TLS handshake with the expected DNS name `DC.saba.local`. A successful TCP connection alone is not sufficient. Do not disable certificate validation and do not fall back to unencrypted LDAP on TCP 389.

The current Portal-side probe can reach the domain controller on TCP 636, but the TLS handshake is reset by the remote host. Therefore AD sign-in must remain disabled until a valid LDAPS certificate is installed and the handshake succeeds.

## Sign-in and provisioning rules

- The user must already exist in ASP.NET Identity; successful AD bind does not auto-create a Portal account.
- The user must have an active company membership.
- Existing Portal lockout, sign-in eligibility, and two-factor requirements remain in force.
- Failed local password checks are not counted as lockout failures before the AD attempt; a failed AD attempt is counted afterward.
- LDAP referrals are disabled so the credential bind cannot silently follow a referral to an unverified endpoint.
