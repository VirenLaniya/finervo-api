using Finervo.Application.Common.Interfaces;
using NSubstitute;

namespace Finervo.UnitTests.Testing.Fakes;

public static class CacheServiceTestFactory
{
    public static ICacheService CreateExecutingFactory()
    {
        var cache = Substitute.For<ICacheService>();

        cache.GetOrCreateAsync(
                Arg.Any<string>(),
                Arg.Any<Func<CancellationToken, ValueTask<object>>>(),
                Arg.Any<TimeSpan?>(),
                Arg.Any<CancellationToken>())
            .Returns(Task.FromException<object>(
                new InvalidOperationException("Unexpected cache type setup.")));

        return cache;
    }

    public static void ConfigureRoleCache(
        ICacheService cache,
        IEnumerable<Finervo.Contracts.Responses.Role.RoleResponseDto> value)
    {
        cache.GetOrCreateAsync<IEnumerable<Finervo.Contracts.Responses.Role.RoleResponseDto>>(
                Arg.Any<string>(),
                Arg.Any<Func<CancellationToken, ValueTask<IEnumerable<Finervo.Contracts.Responses.Role.RoleResponseDto>>>>(),
                Arg.Any<TimeSpan?>(),
                Arg.Any<CancellationToken>())
            .Returns(Task.FromResult(value));
    }
}
