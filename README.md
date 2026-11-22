# iDoc Core API

Identity and Payments. Port 5101. Repository: [idoc-core-api](https://github.com/iDocHealthOrg/idoc-core-api).

Shared libraries are the `src/Shared` submodule ([idoc-backend-shared](https://github.com/iDocHealthOrg/idoc-backend-shared)).

```bash
git clone --recurse-submodules https://github.com/iDocHealthOrg/idoc-core-api.git
dotnet build IDoc.Core.slnx
dotnet run --project src/Hosts/IDoc.Core.Api
```

Postgres must be running with an `idoc_identity` database. The full stack, including Postgres and the gateway, is in [idoc-backend](https://github.com/iDocHealthOrg/idoc-backend).

Identity migrations:

```bash
dotnet ef migrations add <Name> \
  --project src/Modules/IDoc.Identity \
  --startup-project src/Hosts/IDoc.Core.Api \
  --output-dir Persistence/Migrations
```

Pushing to `main` runs `.github/workflows/ci.yml`: build, then a Docker image.
