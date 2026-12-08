using Finervo.Application.Common.Caching;
using Finervo.Application.Common.Interfaces;
using Finervo.Contracts.Responses.Role;
using Finervo.Core.Interfaces.Repositories;
using Finervo.Core.Primitives;
using MediatR;
using System;
using System.Collections.Generic;
using System.Text;

namespace Finervo.Application.Features.Role.Queries.GetRoles
{
    public class GetRolesQueryHandler(IRoleRepository roleRepository, ICacheService cache) : IRequestHandler<GetRolesQuery, Result<IEnumerable<RoleResponseDto>>>
    {
        public async Task<Result<IEnumerable<RoleResponseDto>>> Handle(GetRolesQuery request, CancellationToken cancellationToken)
        {
            try
            {
                var roles =
                    await cache.GetOrCreateAsync<IEnumerable<RoleResponseDto>>(
                        CacheKeys.AllRoles,
                        async token =>
                        {
                            var items = await roleRepository.GetAllAsync(token);

                            return [.. items.Select(r =>
                                new RoleResponseDto(
                                    r.Id,
                                    r.Name,
                                    r.Description,
                                    r.IsActive,
                                    r.LastUpdatedAt
                                )
                            )];
                        },
                        expiration: TimeSpan.FromMinutes(30),
                        ct: cancellationToken
                    );

                return Result<IEnumerable<RoleResponseDto>>.Success(roles);
            }
            catch (Exception ex)
            {
                return Result<IEnumerable<RoleResponseDto>>.Failure(new Error("Role.UnableToFetchRoles", ex.Message));
            }
        }
    }
}
