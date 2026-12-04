# MediCare Deployment Guide

## Current status

This guide describes a future hosting path. The application has not been deployed to Azure. The code has optional Azure SignalR integration; local SignalR is used when no Azure connection string is configured.

Azure App Service, Azure SQL Database, Azure SignalR, and external email/SMS services may incur charges. Do not create or upgrade paid resources unless the project owner approves the cost and checks current pricing.

## Before deployment

1. Merge the intended application changes to main.
2. Confirm the GitHub Actions build workflow succeeds.
3. Choose an approved hosting/database plan and check current costs and regional availability.
4. Prepare secure production settings for the database connection string, admin seed password, document storage path, and any approved notification providers.
5. Decide how medical documents and MRI images will persist. App_Data storage may be ephemeral or unsuitable on hosted instances; use an approved private persistent storage solution before production.

## Application settings

Use the hosting provider's protected application settings. Do not put secrets in source code or committed appsettings.json.

Expected configuration keys:
- ConnectionStrings__DefaultConnection: Azure SQL connection string.
- Seed__AdminPassword: strong administrator seed password, only if the production seeder requires it.
- Documents__StoragePath: writable persistent storage location, if using local document storage.
- Gmail__Address and Gmail__AppPassword: only if Gmail SMTP is approved for production use.
- Twilio__AccountSid, Twilio__AuthToken, and Twilio__FromNumber: only if SMS is approved and configured.
- Azure__SignalR__ConnectionString: only when Azure SignalR has been provisioned.

Gmail/Fake email and Twilio/Fake SMS are selected based on configuration. Confirm production behavior and user preferences before enabling external channels.

## Database migrations

The web project currently applies EF Core migrations during startup. Before production, review this behavior with the deployment owner and confirm database permissions, backups, and migration order. For a controlled deployment, run migrations as an explicit release step, then deploy the application. Never point a local development command at production without an approved change window and backup.

## Azure SignalR

Azure SignalR is activated only when Azure__SignalR__ConnectionString is configured. Otherwise local SignalR is used. After provisioning and configuring the service, verify an authenticated notification update in two browser sessions. Provisioning Azure SignalR can incur charges.

## GitHub Actions

The current .github/workflows/ci.yml workflow restores and builds the .NET solution on pull requests targeting main and pushes to main. It does not run tests or deploy the application.

An Azure deployment workflow is a separate change. It requires an approved hosting target and securely stored publish credentials or federated identity configuration. Do not add deployment credentials until the project owner approves a target and cost.

## Post-deployment checks

- Confirm HTTPS startup and database connectivity.
- Confirm migrations, sign-in, and roles work.
- Check medical-document and MRI access controls with separate accounts.
- Verify notification preferences and in-app SignalR delivery.
- Test one confirmed appointment within 24 hours and confirm only one reminder is recorded.
- Review logs without exposing secrets or patient data.
- Confirm rollback and database backup procedures.
