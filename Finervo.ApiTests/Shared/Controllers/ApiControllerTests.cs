using Finervo.API.Shared.Controllers;
using Finervo.Application.Common.Interfaces;
using Finervo.Core.Primitives;
using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using NSubstitute;
using System.Net;

namespace Finervo.ApiTests.Shared.Controllers;

public sealed class ApiControllerTests
{
    private readonly TestApiController _controller;

    public ApiControllerTests()
    {
        _controller = new TestApiController(
            Substitute.For<ISender>(),
            Substitute.For<ICurrentUserService>());
    }

    [Fact]
    public void HandleGeneric_ShouldReturnOk_WhenResultIsSuccessful()
    {
        var result = Result<int>.Success(42);

        var actionResult = _controller.HandleGeneric(result);

        var okResult = Assert.IsType<OkObjectResult>(actionResult);

        Assert.Equal(StatusCodes.Status200OK, okResult.StatusCode);
        Assert.Same(result, okResult.Value);
    }

    [Fact]
    public void HandleNonGeneric_ShouldReturnOk_WhenResultIsSuccessful()
    {
        var result = Result.Success();

        var actionResult = _controller.HandleNonGeneric(result);

        var okResult = Assert.IsType<OkObjectResult>(actionResult);

        Assert.Equal(StatusCodes.Status200OK, okResult.StatusCode);
        Assert.Same(result, okResult.Value);
    }

    [Fact]
    public void HandleGeneric_ShouldReturnBadRequest_WhenValidationFails()
    {
        var errors = new Dictionary<string, string[]>
        {
            ["email"] = ["Email is required"]
        };

        var result = ValidationErrorResult<int>.WithErrors(errors);

        var actionResult = _controller.HandleGeneric(result);

        var badRequest = Assert.IsType<BadRequestObjectResult>(
            actionResult);

        Assert.Equal(
            StatusCodes.Status400BadRequest,
            badRequest.StatusCode);

        var validationResult =
            Assert.IsType<ValidationErrorResult<int>>(
                badRequest.Value);

        Assert.Equal(
            "Email is required",
            validationResult.ValidationErrors["email"][0]);
    }

    [Fact]
    public void HandleNonGeneric_ShouldReturnBadRequest_WhenValidationFails()
    {
        var errors = new Dictionary<string, string[]>
        {
            ["userName"] = ["Username is required"]
        };

        var result = ValidationErrorResult.WithErrors(errors);

        var actionResult = _controller.HandleNonGeneric(result);

        var badRequest = Assert.IsType<BadRequestObjectResult>(
            actionResult);

        Assert.Equal(
            StatusCodes.Status400BadRequest,
            badRequest.StatusCode);

        var validationResult =
            Assert.IsType<ValidationErrorResult>(
                badRequest.Value);

        Assert.Equal(
            "Username is required",
            validationResult.ValidationErrors["userName"][0]);
    }

    [Fact]
    public void HandleGeneric_ShouldReturnUnauthorized_WhenErrorIsUnauthorized()
    {
        var result = Result<int>.Failure(
            Error.Unauthorized(
                "Auth.InvalidCredentials",
                "Invalid credentials"));

        var actionResult = _controller.HandleGeneric(result);

        var unauthorized = Assert.IsType<UnauthorizedObjectResult>(
            actionResult);

        Assert.Equal(
            StatusCodes.Status401Unauthorized,
            unauthorized.StatusCode);

        Assert.Same(result, unauthorized.Value);
    }

    [Fact]
    public void HandleGeneric_ShouldReturnNotFound_WhenErrorIsNotFound()
    {
        var result = Result<int>.Failure(
            Error.NotFound(
                "User.NotFound",
                "User does not exist"));

        var actionResult = _controller.HandleGeneric(result);

        var notFound = Assert.IsType<NotFoundObjectResult>(
            actionResult);

        Assert.Equal(
            StatusCodes.Status404NotFound,
            notFound.StatusCode);

        Assert.Same(result, notFound.Value);
    }

    [Fact]
    public void HandleGeneric_ShouldReturnConflict_WhenErrorIsConflict()
    {
        var result = Result<int>.Failure(
            Error.Conflict(
                "User.EmailAlreadyExists",
                "Email already exists"));

        var actionResult = _controller.HandleGeneric(result);

        var conflict = Assert.IsType<ConflictObjectResult>(
            actionResult);

        Assert.Equal(
            StatusCodes.Status409Conflict,
            conflict.StatusCode);

        Assert.Same(result, conflict.Value);
    }

    [Fact]
    public void HandleGeneric_ShouldReturnForbidden_WhenErrorIsForbidden()
    {
        var result = Result<int>.Failure(
            Error.Forbidden(
                "Role.UnauthorizedAssignment",
                "Role assignment is not allowed"));

        var actionResult = _controller.HandleGeneric(result);

        var forbidden = Assert.IsType<ObjectResult>(
            actionResult);

        Assert.Equal(
            StatusCodes.Status403Forbidden,
            forbidden.StatusCode);

        Assert.Same(result, forbidden.Value);
    }

    [Fact]
    public void HandleNonGeneric_ShouldReturnBadRequest_WhenErrorIsBadRequest()
    {
        var result = Result.Failure(
            Error.BadRequest(
                "Validation.Failed",
                "The request is invalid"));

        var actionResult = _controller.HandleNonGeneric(result);

        var badRequest = Assert.IsType<BadRequestObjectResult>(
            actionResult);

        Assert.Equal(
            StatusCodes.Status400BadRequest,
            badRequest.StatusCode);

        Assert.Same(result, badRequest.Value);
    }

    [Fact]
    public void HandleGeneric_ShouldReturnBadRequest_WhenErrorHasUnhandledStatus()
    {
        var result = Result<int>.Failure(
            Error.ServerError(
                "Server.Error",
                "Unexpected server error"));

        var actionResult = _controller.HandleGeneric(result);

        var badRequest = Assert.IsType<BadRequestObjectResult>(
            actionResult);

        Assert.Equal(
            StatusCodes.Status400BadRequest,
            badRequest.StatusCode);

        Assert.Same(result, badRequest.Value);
    }

    private sealed class TestApiController(
        ISender sender,
        ICurrentUserService currentUserService)
        : ApiController(sender, currentUserService)
    {
        public IActionResult HandleGeneric<T>(Result<T> result)
        {
            return HandleResult(result);
        }

        public IActionResult HandleNonGeneric(Result result)
        {
            return HandleResult(result);
        }
    }
}