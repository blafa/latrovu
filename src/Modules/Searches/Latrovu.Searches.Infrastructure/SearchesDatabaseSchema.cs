using System.Diagnostics;
using Latrovu.BuildingBlocks.Infrastructure.Persistence;
using Microsoft.Extensions.Hosting;
using Npgsql;

namespace Latrovu.Searches.Infrastructure;

public sealed class SearchesDatabaseSchema(NpgsqlDataSource dataSource, ILogger<SearchesDatabaseSchema> logger) : IHostedService
{
    private const string CreateSql = """
        CREATE EXTENSION IF NOT EXISTS postgis;
        CREATE TABLE IF NOT EXISTS searches (
            id             uuid PRIMARY KEY,
            seeker_address text NOT NULL,
            channel        text NOT NULL,
            name           text NOT NULL,
            language       text NOT NULL,
            criteria       jsonb NOT NULL,
            status         text NOT NULL,
            created_at     timestamptz NOT NULL DEFAULT now(),
            updated_at     timestamptz NOT NULL DEFAULT now()
        );
        CREATE INDEX IF NOT EXISTS ix_searches_seeker ON searches (seeker_address);
        ALTER TABLE searches ADD COLUMN IF NOT EXISTS place_refs jsonb;
        ALTER TABLE searches ADD COLUMN IF NOT EXISTS area geometry(MultiPolygon, 2056);
        CREATE INDEX IF NOT EXISTS ix_searches_area ON searches USING gist (area);
        CREATE TABLE IF NOT EXISTS search_alerts (
            search_id  uuid NOT NULL REFERENCES searches (id) ON DELETE CASCADE,
            listing_id uuid NOT NULL,
            created_at timestamptz NOT NULL DEFAULT now(),
            PRIMARY KEY (search_id, listing_id)
        );
        CREATE TABLE IF NOT EXISTS matchable_listings (
            listing_id         uuid PRIMARY KEY,
            location           geometry(Point, 2056) NOT NULL,
            location_precision text NOT NULL,
            offer_type         text,
            rooms              numeric,
            price_chf          numeric,
            living_area_m2     numeric,
            available_from     text,
            title              text,
            city               text,
            updated_at         timestamptz NOT NULL DEFAULT now()
        );
        CREATE INDEX IF NOT EXISTS ix_matchable_listings_location ON matchable_listings USING gist (location);
        ALTER TABLE matchable_listings ADD COLUMN IF NOT EXISTS features text[];
        ALTER TABLE matchable_listings ADD COLUMN IF NOT EXISTS denied_features text[];
        CREATE TABLE IF NOT EXISTS processed_search_requests (
            source_id    text PRIMARY KEY,
            processed_at timestamptz NOT NULL DEFAULT now()
        );
        CREATE TABLE IF NOT EXISTS search_sent_messages (
            message_id text PRIMARY KEY,
            search_id  uuid NOT NULL REFERENCES searches (id) ON DELETE CASCADE,
            sent_at    timestamptz NOT NULL DEFAULT now()
        );
        """;

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        Stopwatch stopwatch = Stopwatch.StartNew();
        await using NpgsqlCommand command = dataSource.CreateCommand(SchemaLock.Wrap(CreateSql));
        await command.ExecuteNonQueryAsync(cancellationToken);
        logger.LogInformation("Searches schema ensured in {ElapsedMs} ms", stopwatch.ElapsedMilliseconds);
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
