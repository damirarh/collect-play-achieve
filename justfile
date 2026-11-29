# starts preconfigured Docker Sandboxes
start-sbx:
    sbx env run ./sbxenv.yaml

# installs Node dependencies locally
setup-web:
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
