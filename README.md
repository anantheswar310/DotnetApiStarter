# Dotnet API Starter

## Introduction

This project is a robust .NET API starter template designed for enterprise-grade applications. It features a layered architecture, standardized patterns, and integrations for modern DevOps, authentication, logging, error handling, and configuration management. The solution is ready for deployment to Azure App Service, IIS, and supports private NuGet feeds and Artifactory integration.

## Feature List

- **Project Structure & Architecture**

  - Layered architecture with clear separation of concerns
  - Defined naming conventions

- **DevOps & CI/CD**

  - Build agent setup for .NET projects (VM-based)
  - CI/CD pipelines for build, test, and deploy
  - Pipelines for Azure App Service and IIS deployments
  - Release pipelines
  - Artifactory repository integration for publishing and consuming packages
  - Private NuGet feed setup and usage
  - (Planned) Deployment pipelines for Angular/React and IaC with Terraform

- **Database**

  - Entity Framework Core setup
  - Dapper + SQL Kata integration

- **API Cross-Cutting Concerns**
  - Standardized authentication/authorization
  - Azure App Registration and Azure AD integration
  - Token validation
  - (Planned) Token refresh and RBAC
  - Centralized logging (File System, Application Insights)
  - Global error handling and custom exception middleware
  - Standardized error messages
  - Centralized app settings and environment-level configuration
  - Key Vault/Secret Manager integration
  - Standardized CORS policy
  - FluentValidation integration
  - AutoMapper integration

## Getting Started

1. **Installation**

   - Clone the repository
   - Ensure .NET 8 SDK is installed
   - Restore NuGet packages (`dotnet restore`)
   - Update configuration files as needed (see `appsettings.json` and environment-specific files)

2. **Software Dependencies**

   - .NET 8 SDK
   - EF Core, Dapper, SQL Kata
   - FluentValidation, AutoMapper
   - Azure CLI (for Azure deployment)

3. **Build & Run**

   - Build: `dotnet build AZF.InnerSource.DotnetApiStarter.sln`
   - Run: `dotnet run --project AZF.InnerSource.DotnetApiStarter.API`
   - Test: `dotnet test AZF.InnerSource.DotnetApiStarter.sln`

4. **Deployment**
   - Azure App Service: Use provided pipeline or deploy manually
   - IIS: Use provided pipeline or publish via Visual Studio
   - Artifactory/NuGet: Configure feeds in `nuget.config`

## Contribute

Contributions are welcome! Please fork the repository, create a feature branch, and submit a pull request. For major changes, open an issue first to discuss what you would like to change.

Refer to these [guidelines](https://docs.microsoft.com/en-us/azure/devops/repos/git/create-a-readme?view=azure-devops) for creating good readme files. Inspiration:

- [ASP.NET Core](https://github.com/aspnet/Home)
- [Visual Studio Code](https://github.com/Microsoft/vscode)
