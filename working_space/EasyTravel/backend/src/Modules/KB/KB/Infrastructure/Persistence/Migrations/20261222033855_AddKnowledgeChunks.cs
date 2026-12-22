using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace KB.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddKnowledgeChunks : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                """
                CREATE EXTENSION IF NOT EXISTS vector;

                CREATE TABLE kb.knowledge_chunks (
                    id uuid PRIMARY KEY,
                    source_type varchar(12) NOT NULL,
                    source_id uuid NOT NULL,
                    place_id uuid NOT NULL REFERENCES kb.places(id) ON DELETE CASCADE,
                    content varchar(4000) NOT NULL,
                    content_hash char(64) NOT NULL,
                    embedding vector(768) NOT NULL,
                    embedding_model varchar(100) NOT NULL,
                    created_at timestamptz NOT NULL,
                    updated_at timestamptz NOT NULL,
                    CONSTRAINT uq_knowledge_chunks_source UNIQUE (source_type, source_id)
                );

                CREATE INDEX ix_knowledge_chunks_place_id
                    ON kb.knowledge_chunks (place_id);

                CREATE INDEX ix_knowledge_chunks_embedding
                    ON kb.knowledge_chunks
                    USING hnsw (embedding vector_cosine_ops);
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DROP TABLE IF EXISTS kb.knowledge_chunks;");
        }
    }
}
