# StoneHub

Marketplace app connecting marble & granite dealers/wholesalers/manufacturers with buyers
(retail, builders, architects, contractors, shop owners).

Status: early development — backend scaffold in place, mobile app not yet started.

See [ARCHITECTURE.md](ARCHITECTURE.md) for the system design and the reasoning behind it.

## Planned repo layout

This folder currently holds the backend solution (`StoneHub/`, containing `StoneHub.slnx`).
As the project grows, the plan is three independent repos:

- `StoneHub.Api` — .NET backend
- `StoneHub.Mobile` — React Native app
- `StoneHub.Admin` — admin web panel (built later)

## Getting started

Backend prerequisites and run instructions will be filled in once the database and local
dev setup (Docker Compose) exist.

## Deploying the API

Production is a single EC2 host: the API runs as a self-contained linux-x64 build in
`/opt/stonehub`, started by the `stonehub-api` systemd service, behind Caddy (HTTPS) on
`127.0.0.1:5000`. Postgres runs in the `stonehub-postgres` Docker container on the same host.

```bash
cp deploy/deploy.env.example deploy/deploy.env   # once; set host, key path, public URL
deploy/deploy.sh                                 # SKIP_TESTS=1 to skip dotnet test
```

The script deploys only a clean, pushed commit. It tests, publishes, uploads, backs up the
running build, swaps the binaries in place (server-side config is never overwritten),
restarts the service, and smoke-checks the public URL — rolling back automatically if the
new build doesn't come up. Releases and the last 3 backups live in `/opt/stonehub-releases`;
`/opt/stonehub/REVISION` holds the commit that's live.

EF migrations are applied by the API on startup when `Database__MigrateOnStartup=true`. If it's
unset, they run only in Development (see `Program.cs`). A rollback restores the previous binaries
but does not revert migrations.

Prod still runs with `ASPNETCORE_ENVIRONMENT=Development`. To move it to Production, in this order:

1. Deploy a build that has the setting, and leave the environment alone for that deploy.
2. On the server, check where the connection string, `Jwt`, `R2` and `Admin` settings come from.
   Anything only in `appsettings.Development.json` stops loading in Production, so move it to the
   systemd unit or `appsettings.json` first.
3. Set `Database__MigrateOnStartup=true` and `ASPNETCORE_ENVIRONMENT=Production` together in the
   systemd unit, then run `systemctl daemon-reload` and restart.
4. Check that `/api/v1/categories` answers 200 and `/openapi/v1.json` answers 404.
