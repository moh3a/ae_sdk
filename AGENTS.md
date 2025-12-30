# Repository Purpose

This repository contains a TypeScript implementation of the AliExpress SDK and its .NET port. It serves as a blueprint and reference for building AliExpress integrations in different ecosystems.

# Development Guidelines

- Ensure that every change builds and tests the .NET solution.
- Run `dotnet build` and `dotnet test` before committing.
- After making changes, add or update unit tests to maintain and improve coverage over time.

# Testing Requirements

## Unit Testing
All new code must include unit tests:
- **Models**: Test all properties, validation, and serialization
- **Services**: Test all public methods with various inputs
- **Signature Generation**: Verify against documented examples
- **Configuration**: Test loading from all sources (JSON, environment variables)

## Integration Testing
For components that interact with external systems:
- Mock HTTP responses for API client tests
- Test authentication flows end-to-end where possible
- Verify request/response persistence functionality

## Test Coverage Goals
- Minimum 80% code coverage
- 100% coverage for critical paths (authentication, signature generation)
- All public APIs must have tests

## Console Harness Testing
The console harness includes:
- Parameter validation tests (no params, incremental params)
- Command execution tests
- Configuration loading tests
- Service registration tests

## Running Tests

```bash
# Run all tests
dotnet test

# Run with coverage
dotnet test --collect "XPlat Code Coverage"

# Run specific test file
dotnet test --filter "FullyQualifiedName~SignatureServiceTests"
```

## Test Structure
- Keep test methods focused on a single behavior
- Use descriptive test names: `MethodName_Scenario_ExpectedResult`
- Arrange-Act-Assert pattern
- Maximum 20 lines per test method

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

