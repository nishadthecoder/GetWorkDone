using FluentAssertions;
using GetWorkDone.Domain.SharedKernel;

namespace GetWorkDone.UnitTests.SharedKernel;

public sealed class ResultTests
{
    [Fact]
    public void Success_HasNoError_AndIsSuccess()
    {
        var result = Result.Success();

        result.IsSuccess.Should().BeTrue();
        result.IsFailure.Should().BeFalse();
        result.Error.Should().Be(DomainError.None);
    }

    [Fact]
    public void Failure_CarriesError_AndIsFailure()
    {
        var error = DomainError.NotFound("Booking.NotFound", "Booking was not found.");
        var result = Result.Failure(error);

        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(error);
    }

    [Fact]
    public void SuccessWithValue_ExposesValue()
    {
        var result = Result.Success(42);

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().Be(42);
    }

    [Fact]
    public void AccessingValueOnFailure_Throws()
    {
        var result = Result.Failure<int>(DomainError.Conflict("X", "conflict"));

        var act = () => result.Value;

        act.Should().Throw<InvalidOperationException>();
    }

    [Fact]
    public void Create_WithNull_ReturnsNullValueError()
    {
        var result = Result.Create<string>(null);

        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(DomainError.NullValue);
    }

    [Fact]
    public void Create_WithValue_ReturnsSuccess()
    {
        var result = Result.Create("hello");

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().Be("hello");
    }

    [Fact]
    public void SuccessfulResult_CannotCarryError()
    {
        var act = () => new TestResult(true, DomainError.Conflict("X", "boom"));

        act.Should().Throw<InvalidOperationException>()
            .WithMessage("*successful result cannot carry an error*");
    }

    [Fact]
    public void FailedResult_MustCarryError()
    {
        var act = () => new TestResult(false, DomainError.None);

        act.Should().Throw<InvalidOperationException>()
            .WithMessage("*must carry an error*");
    }

    [Theory]
    [InlineData(ErrorType.Validation)]
    [InlineData(ErrorType.NotFound)]
    [InlineData(ErrorType.Conflict)]
    [InlineData(ErrorType.Unauthorized)]
    [InlineData(ErrorType.Forbidden)]
    [InlineData(ErrorType.Failure)]
    public void ErrorFactories_SetExpectedType(ErrorType expected)
    {
        var error = expected switch
        {
            ErrorType.Validation => DomainError.Validation("c", "m"),
            ErrorType.NotFound => DomainError.NotFound("c", "m"),
            ErrorType.Conflict => DomainError.Conflict("c", "m"),
            ErrorType.Unauthorized => DomainError.Unauthorized("c", "m"),
            ErrorType.Forbidden => DomainError.Forbidden("c", "m"),
            _ => DomainError.Failure("c", "m"),
        };

        error.Type.Should().Be(expected);
    }

    private sealed class TestResult(bool isSuccess, DomainError error) : Result(isSuccess, error);
}
