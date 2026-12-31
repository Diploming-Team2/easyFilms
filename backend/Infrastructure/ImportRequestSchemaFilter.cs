using System.Text.Json.Nodes;
using backend.DTO.Converters;
using Microsoft.OpenApi;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace backend.Infrastructure
{
    //purely for Swagger testing, can be removed with almost no problem
    //(make sure to remove "options.SchemaFilter<ImportRequestSchemaFilter>();" in Program.cs)
    public class ImportRequestSchemaFilter : ISchemaFilter
    {
        public void Apply(IOpenApiSchema schema, SchemaFilterContext context)
        {
            if (schema is not OpenApiSchema concreteSchema)
                return;

            if (context.Type == typeof(ImportSingleMovieRequest))
            {
                concreteSchema.Examples =
                [
                    new JsonObject
                    {
                        ["archiveIdentifier"] = "https://archive.org/details/night_of_the_living_dead",
                        ["tmdbId"] = null,
                        ["markAsVerified"] = true
                    }
                ];
            }
            else if (context.Type == typeof(ImportSingleAnimeRequest))
            {
                concreteSchema.Examples =
                [
                    new JsonObject
                    {
                        ["archiveIdentifier"] = "https://archive.org/details/example-anime",
                        ["aniListId"] = null,
                        ["markAsVerified"] = true
                    }
                ];
            }
            else if (context.Type == typeof(ImportSingleSeriesRequest))
            {
                concreteSchema.Examples =
                [
                    new JsonObject
                    {
                        ["archiveIdentifier"] = "https://archive.org/details/example-series",
                        ["tmdbTvId"] = null,
                        ["defaultSeasonNumber"] = 1,
                        ["mediaTypeOverride"] = null,
                        ["markAsVerified"] = true
                    }
                ];
            }
            else if (context.Type == typeof(ImportSingleYouTubeRequest))
            {
                concreteSchema.Examples =
                [
                    new JsonObject
                    {
                        ["videoUrlOrId"] = "https://www.youtube.com/watch?v=dQw4w9WgXcQ",
                        ["mediaType"] = "Movie",
                        ["tmdbId"] = null,
                        ["markAsVerified"] = true
                    }
                ];
            }
        }
    }
}

