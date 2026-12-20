# starts preconfigured Docker Sandboxes
start-sbx:
    sbx env run ./sbxenv.yaml

# installs Node dependencies locally
setup-web: build-api
    cd web && pnpm install

# installs Husky.NET Git hooks locally
setup-husky:
    dotnet tool restore
    dotnet husky install

# runs all setup tasks
setup: setup-web setup-husky

# formats C# code
format-api:
    dotnet csharpier format ./api

# formats TypeScript code
format-web:
    cd web && pnpm format

# formats all code
format: format-api format-web

# builds the API project
build-api:
    dotnet build api/CollectPlayAchieve.slnx

# builds the web project
build-web:
    cd web && pnpm build

# builds all code
build: build-api build-web

# lints OpenAPI specification
lint-openapi: build-api
    cd web && pnpm lint:openapi

# lints web code
lint-web:
    cd web && pnpm lint

# lints all code
lint: lint-openapi lint-web

# runs API tests
test-api:
    cd api && dotnet test --project CollectPlayAchieve.Api.Tests

# runs web tests
test-web:
    cd web && pnpm test && pnpm test:e2e && pnpm test:e2e:full

# runs all tests
test: test-api test-web
