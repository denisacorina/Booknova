using Ardalis.Result;
using FluentValidation;
using MediatR;

namespace Booknova.Application.Common.Behaviors;

public sealed class ValidationBehavior<TRequest, TResponse>(IEnumerable<IValidator<TRequest>> validators)
    : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
{
    public async Task<TResponse> Handle(TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken ct)
    {
        if (!validators.Any()) return await next(ct);

        var context = new ValidationContext<TRequest>(request);
        var failures = (await Task.WhenAll(validators.Select(v => v.ValidateAsync(context, ct))))
            .SelectMany(r => r.Errors)
            .Where(f => f is not null)
            .ToList();

        if (failures.Count == 0) return await next(ct);

        // If TResponse is an Ardalis.Result type, return invalid result instead of throwing
        var responseType = typeof(TResponse);
        if (responseType.IsGenericType && responseType.GetGenericTypeDefinition() == typeof(Result<>))
        {
            var errorMessages = failures.Select(f => f.ErrorMessage).ToArray();
            var resultMethod = typeof(Result<>)
                .MakeGenericType(responseType.GenericTypeArguments[0])
                .GetMethod(nameof(Result.Invalid), [typeof(IEnumerable<ValidationError>)]);
            var validationErrors = failures.Select(f => new ValidationError(f.PropertyName, f.ErrorMessage, f.ErrorCode, ValidationSeverity.Error));
            return (TResponse)resultMethod!.Invoke(null, [validationErrors])!;
        }

        if (responseType == typeof(Result))
        {
            var validationErrors = failures.Select(f => new ValidationError(f.PropertyName, f.ErrorMessage, f.ErrorCode, ValidationSeverity.Error));
            return (TResponse)(object)Result.Invalid(validationErrors);
        }

        throw new ValidationException(failures);
    }
}
