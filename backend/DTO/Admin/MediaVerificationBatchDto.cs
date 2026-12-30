namespace backend.DTO.Admin
{
    public record MediaVerificationBatchDto
    (
        List<Guid> MediaItemIds
    );

    public record MediaVerificationBatchResultDto
    (
        string Message,
        int AffectedCount,
        int AlreadyInTargetStateCount,
        List<Guid> SkippedIds,
        List<Guid> NotFoundIds
    );
}

