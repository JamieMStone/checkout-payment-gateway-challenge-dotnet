# Payment Gateway Challenge - .NET Solution

## Solution Overview

This is a C# implementation of the Payment Gateway API challenge, that acts as a proxy between merchants and a bank simulator. The solution provides endpoints to process a payment and to retrieve a payment, with request validation and error handling without exposing sensitive information.

The architecture splits the logic into three distinct projects, `.Api`, `.Services`, and `.Core` to seperate concerns. It is designed to be easily extended in the future while maintaining testability and maintainability.

## Project Structure

```
src/
    PaymentGateway.Api       - contains the controllers and Setup, doing some light orchestration and request validation where necessary.
    PaymentGateway.Services  - contains the business logic and orchestration of the payment process.
    PaymentGateway.Core      - contains the domain models and enums that are used to communicate between the `Api` and `Services` layers.
test/
    PaymentGateway.Api.Tests - Unit and E2E tests for API and service layers
PaymentGateway.sln           - Solution file
```

## Development Process & Key Decisions

### 1. Initial Architecture (PostPayment Endpoint)
Started by implementing the `PostPayment` endpoint to process payments. Created a basic `Service/Client/Repository` pattern to separate concerns and avoid calling the payment provider directly from the controller.

### 2. Introduced interfaces for abstraction
Made interfaces for the repository layer to enable proper dependency injection and testing.

### 3. Project Restructuring
Split the solution into three separate projects (`Api`, `Services`, `Core`) for better organization and maintainability:
- **Api**: controllers
- **Services**: Business logic and orchestration
- **Core**: Shared domain models

### 4. Request Validation
Implemented data annotations for the `PostPaymentRequest` with comprehensive validation including:
- Card number validation
- Expiry date validation (must be in the future)
- Amount validation (must be positive)
- Currency code enforcement (only GBP, EUR, USD)
- CVV validation (stored as string for consistency)

### 5. Error Handling Strategy
**Key Decision**: Created a dedicated `PaymentProviderException` to capture errors from the payment provider. Rather than returning this exception to the consumer, we log it internally and return a standardized API response (`PaymentResponse` with declined status).

**Reasoning**: This prevents leaking sensitive information and provides a clean, consistent API contract.

### 6. Security & Data Masking
**Key Decision**: We explicitly choose not to return response content from the payment provider to consumers or include it in logs. This prevents accidental exposure of sensitive data like full card numbers or provider-specific error messages.

**In a production system**, we would implement a redactor/masker to sanitize logs and responses, allowing debugging while protecting sensitive information.

### 7. Logging
Added logging for errors in both `PaymentsController` and `PaymentProviderClient` to aid with debugging and monitoring, while ensuring sensitive data is not exposed.

### 8. Testing
Created comprehensive unit tests for the API and service layers, along with E2E tests that integrate with the bank simulator. Tests validate:
- Happy path payment processing
- Validation error handling
- Payment retrieval
- Service layer orchestration

## Production Considerations & Trade-offs

This solution makes some trade-offs between the complexity of the challenge and what would be acceptable in a production system:

### Data Annotations vs. In-Code Validation
**Trade-off**: Used data annotations (e.g. `[Range]`, `[Length]`, `[RegularExpression]`) for most validation to automatically generate OpenAPI/Swagger documentation with constraints, providing consumers with a clear contract to follow. 
However, not all validation rules can be expressed with data annotations (expiry date validation (must be in the future)). These rules are validated in the service layer instead as custom code.
This hybrid approach is acceptable, purposefully not duplicating the rules in both the API and service layers to prevent drift, but it does mean that the validation rules in the service layer are not reflected in the Swagger docs.

### Custom Exception for Better Logging
**Decision**: Created `PaymentProviderException` specifically to capture and log provider errors separately from application errors. This would allow filtering logs by error type.

**Production extension**: In production, this exception would feed into structured logging (e.g. Serilog) with trace IDs, allowing engineers to trace a failed payment through the entire stack.

### Data Masking Strategy
**Current state**: We purposefully don't return or log any data returned from the payment provider, as we're not currently redacting it. This is secure but limits our ability to debug issues with the payment provider.

**Production implementation needed**: A dedicated data masking service would:
- Redact card numbers (show only last 4 digits)
- Mask CVV and other sensitive fields
- Sanitize provider-specific error messages that might leak details
- Apply this masking consistently across logs, metrics, and error responses

This would allow us to log data returned from the provider, giving more detailed debugging information while maintaining security.

## Running the Solution

1. Start the bank simulator:
   ```bash
   docker-compose up
   ```

2. Build and run the API:
   ```bash
   dotnet build
   dotnet run --project src/PaymentGateway.Api
   ```

3. Run tests:
   ```bash
   dotnet test
   ```

## API Endpoints

- `POST /payments` - Process a payment
- `GET /payments/{id}` - Retrieve payment status

## Example POST request

```
{
  "card_number": "2222405343248877",
  "expiry_date": "04/2027",
  "currency": "GBP",
  "amount": 100,
  "cvv": "123"
}
```
