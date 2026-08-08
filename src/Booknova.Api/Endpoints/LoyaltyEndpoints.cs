using Ardalis.Result;
using Booknova.Application.Loyalty.Commands.AddLoyaltyPoints;
using Booknova.Application.Loyalty.Commands.CreateLoyaltyWallet;
using Booknova.Application.Loyalty.Commands.CreateReferral;
using Booknova.Application.Loyalty.Commands.RedeemLoyaltyPoints;
using Booknova.Application.Loyalty.Queries.GetLoyaltyLeaderboard;
using Booknova.Application.Loyalty.Queries.GetLoyaltyWallet;
using Booknova.Application.Loyalty.Queries.GetRebookingCandidates;
using Booknova.Application.Loyalty.Queries.GetReferralsByClient;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace Booknova.Api.Endpoints;

public static class LoyaltyEndpoints
{
    public static WebApplication MapLoyaltyEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/api/loyalty").WithTags("Loyalty").RequireAuthorization();

        // POST /api/loyalty/wallet — create wallet for a client
        group.MapPost("/wallet", async (CreateWalletRequest request, ISender sender, CancellationToken ct) =>
        {
            var command = new CreateLoyaltyWalletCommand(request.ClientId, request.ReferralCode, request.UsedReferralCode);
            var result = await sender.Send(command, ct);

            if (result.Status == ResultStatus.Conflict) return Results.Conflict(new { error = result.Errors.FirstOrDefault() });
            if (!result.IsSuccess) return Results.BadRequest(new { errors = result.ValidationErrors });

            return Results.Created($"/api/loyalty/wallet/{result.Value.Id}",
                new { result.Value.Id, result.Value.ReferralCode });
        });

        // POST /api/loyalty/wallet/{id}/points — add points to a wallet
        group.MapPost("/wallet/{id:guid}/points", async (Guid id, AddPointsRequest request, ISender sender, CancellationToken ct) =>
        {
            var command = new AddLoyaltyPointsCommand(id, request.Points, request.Reason ?? "Manual adjustment");
            var result = await sender.Send(command, ct);

            if (result.Status == ResultStatus.NotFound) return Results.NotFound();
            if (!result.IsSuccess) return Results.BadRequest(new { errors = result.ValidationErrors });

            var v = result.Value;
            return Results.Ok(new { v.Id, v.ClientId, v.Points, v.CashbackBalance, v.ReferralCode });
        });

        // POST /api/loyalty/wallet/{id}/redeem — redeem points from a wallet
        group.MapPost("/wallet/{id:guid}/redeem", async (Guid id, RedeemRewardRequest request, ISender sender, CancellationToken ct) =>
        {
            var command = new RedeemLoyaltyPointsCommand(id, request.Cost, request.RewardTitle);
            var result = await sender.Send(command, ct);

            if (result.Status == ResultStatus.NotFound) return Results.NotFound();
            if (!result.IsSuccess)
                return Results.BadRequest(new { error = result.ValidationErrors.FirstOrDefault()?.ErrorMessage });

            var v = result.Value;
            return Results.Ok(new { v.Id, v.ClientId, Points = v.RemainingPoints, v.CashbackBalance, v.ReferralCode });
        });

        // GET /api/loyalty/wallet/by-client/{clientId} — get wallet by client
        group.MapGet("/wallet/by-client/{clientId:guid}", async (Guid clientId, ISender sender, CancellationToken ct) =>
        {
            var result = await sender.Send(new GetLoyaltyWalletQuery(clientId), ct);
            if (result.Status == ResultStatus.NotFound) return Results.NotFound();

            var v = result.Value;
            return Results.Ok(new
            {
                v.Id, v.ClientId, v.Points, v.CashbackBalance, v.ReferralCode,
                RecentReferrals = v.RecentReferrals
            });
        });

        // POST /api/loyalty/referrals — create a referral and award points
        group.MapPost("/referrals", async (CreateReferralRequest request, ISender sender, CancellationToken ct) =>
        {
            if (request.ReferrerClientId == request.ReferredClientId)
                return Results.BadRequest(new { error = "Referrer and referred client cannot be the same." });

            var command = new CreateReferralCommand(request.ReferrerClientId, request.ReferredClientId, request.RewardPoints);
            var result = await sender.Send(command, ct);

            if (result.Status == ResultStatus.Conflict) return Results.Conflict(new { error = result.Errors.FirstOrDefault() });
            if (!result.IsSuccess) return Results.BadRequest(new { errors = result.ValidationErrors });

            return Results.Created($"/api/loyalty/referrals/{result.Value.Id}", new { result.Value.Id });
        });

        // GET /api/loyalty/referrals/by-client/{clientId} — list referrals by referrer
        group.MapGet("/referrals/by-client/{clientId:guid}", async (Guid clientId, ISender sender, CancellationToken ct) =>
        {
            var result = await sender.Send(new GetReferralsByClientQuery(clientId), ct);
            return Results.Ok(result.Value);
        });

        // GET /api/loyalty/rebooking-candidates?days=30
        group.MapGet("/rebooking-candidates", async ([FromQuery] int days, ISender sender, CancellationToken ct) =>
        {
            var result = await sender.Send(new GetRebookingCandidatesQuery(days), ct);
            return Results.Ok(result.Value);
        });

        // GET /api/loyalty/leaderboard?topN=10
        group.MapGet("/leaderboard", async ([FromQuery] int topN, ISender sender, CancellationToken ct) =>
        {
            var result = await sender.Send(new GetLoyaltyLeaderboardQuery(topN), ct);
            return Results.Ok(result.Value);
        });

        return app;
    }

    public sealed record CreateWalletRequest(Guid ClientId, string ReferralCode, string? UsedReferralCode = null);
    public sealed record AddPointsRequest(int Points, string? Reason = null);
    public sealed record CreateReferralRequest(Guid ReferrerClientId, Guid ReferredClientId, int RewardPoints);
    public sealed record RedeemRewardRequest(int Cost, string RewardTitle);
}
