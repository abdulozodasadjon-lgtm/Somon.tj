using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Data;

public static class AppDbInitializer
{
    private const string SchemaCompatibilitySql = """
        BEGIN;

        ALTER TABLE "Categories"
            ADD COLUMN IF NOT EXISTS "Description" character varying(1000) NOT NULL DEFAULT '';

        ALTER TABLE "Products"
            ADD COLUMN IF NOT EXISTS "City" character varying(100) NOT NULL DEFAULT '',
            ADD COLUMN IF NOT EXISTS "Address" character varying(250) NOT NULL DEFAULT '',
            ADD COLUMN IF NOT EXISTS "UserId" integer,
            ADD COLUMN IF NOT EXISTS "CreatedAt" timestamp with time zone NOT NULL DEFAULT now();
        ALTER TABLE "Products" ALTER COLUMN "UserId" SET NOT NULL;

        ALTER TABLE "Reviews"
            ADD COLUMN IF NOT EXISTS "UserId" integer,
            ADD COLUMN IF NOT EXISTS "CreatedAt" timestamp with time zone NOT NULL DEFAULT now();
        ALTER TABLE "Reviews" ALTER COLUMN "UserId" SET NOT NULL;

        ALTER TABLE "Favorites"
            ADD COLUMN IF NOT EXISTS "UserId" integer,
            ADD COLUMN IF NOT EXISTS "ProductId" integer,
            ADD COLUMN IF NOT EXISTS "CreatedAt" timestamp with time zone NOT NULL DEFAULT now();
        ALTER TABLE "Favorites" ALTER COLUMN "UserId" SET NOT NULL;
        ALTER TABLE "Favorites" ALTER COLUMN "ProductId" SET NOT NULL;

        DO $migration$
        BEGIN
            IF EXISTS (
                SELECT 1 FROM information_schema.columns
                WHERE table_schema = current_schema()
                  AND table_name = 'Reviews'
                  AND column_name = 'ProductId'
            ) THEN
                ALTER TABLE "Reviews" ALTER COLUMN "ProductId" DROP NOT NULL;
            END IF;

            IF NOT EXISTS (SELECT 1 FROM pg_constraint WHERE conname = 'FK_Products_Users_UserId') THEN
                ALTER TABLE "Products"
                    ADD CONSTRAINT "FK_Products_Users_UserId"
                    FOREIGN KEY ("UserId") REFERENCES "Users" ("Id") ON DELETE RESTRICT;
            END IF;

            IF NOT EXISTS (SELECT 1 FROM pg_constraint WHERE conname = 'FK_Reviews_Users_UserId') THEN
                ALTER TABLE "Reviews"
                    ADD CONSTRAINT "FK_Reviews_Users_UserId"
                    FOREIGN KEY ("UserId") REFERENCES "Users" ("Id") ON DELETE CASCADE;
            END IF;

            IF NOT EXISTS (SELECT 1 FROM pg_constraint WHERE conname = 'FK_Favorites_Users_UserId') THEN
                ALTER TABLE "Favorites"
                    ADD CONSTRAINT "FK_Favorites_Users_UserId"
                    FOREIGN KEY ("UserId") REFERENCES "Users" ("Id") ON DELETE CASCADE;
            END IF;

            IF NOT EXISTS (SELECT 1 FROM pg_constraint WHERE conname = 'FK_Favorites_Products_ProductId') THEN
                ALTER TABLE "Favorites"
                    ADD CONSTRAINT "FK_Favorites_Products_ProductId"
                    FOREIGN KEY ("ProductId") REFERENCES "Products" ("Id") ON DELETE CASCADE;
            END IF;
        END
        $migration$;

        CREATE INDEX IF NOT EXISTS "IX_Products_UserId" ON "Products" ("UserId");
        CREATE INDEX IF NOT EXISTS "IX_Reviews_UserId_CreatedAt" ON "Reviews" ("UserId", "CreatedAt");
        CREATE INDEX IF NOT EXISTS "IX_Favorites_UserId_ProductId" ON "Favorites" ("UserId", "ProductId");

        COMMIT;
        """;

    public static async Task InitializeAsync(AppDbContext db, CancellationToken cancellationToken = default)
    {
        await db.Database.EnsureCreatedAsync(cancellationToken);
        await db.Database.ExecuteSqlRawAsync(SchemaCompatibilitySql, cancellationToken);
    }
}
