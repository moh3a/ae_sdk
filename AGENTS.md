# Repository Purpose

This repository contains a TypeScript implementation of the AliExpress SDK and its .NET port. It serves as a blueprint and reference for building AliExpress integrations in different ecosystems.

# Development Guidelines

- Ensure that every change builds and tests the .NET solution.
- Run `dotnet build` and `dotnet test` before committing.
- After making changes, add or update unit tests to maintain and improve coverage over time.

## NopCommerce Plugin Implementation Plan
- [ ] Review the provided documentation on writing NopCommerce plugins and the Visual Studio template structure to capture required conventions and extension points.
- [ ] Define the plugin's high-level architecture, including catalog synchronization flow, AliExpress API integration touchpoints, configuration settings, and background tasks.
- [ ] Scaffold a new plugin project in a dedicated root-level folder using the official template as a baseline, adapting namespaces and project metadata for AliExpress drop shipping.
- [ ] Integrate the existing AliExpress SDK into the plugin solution, establishing service abstractions for product search, catalog import, and order fulfillment.
- [ ] Implement catalog import features, including UI components for searching AliExpress products, mapping product data, and persisting selections into the NopCommerce catalog.
- [ ] Implement drop-shipping order automation, handling order placement to AliExpress, tracking statuses, and synchronizing fulfillment updates back to NopCommerce.
- [ ] Add administrative configuration pages, localization resources, and permission management required for managing the plugin within NopCommerce.
- [ ] Create automated tests, sample configuration instructions, and deployment documentation to validate and support the plugin.

Next item to action: Review the documentation resources above and mark the first step as completed once finished.

