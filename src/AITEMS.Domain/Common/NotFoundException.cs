namespace AITEMS.Domain.Common;

/// <summary>The record asked for does not exist (or was deleted).</summary>
public class NotFoundException(string what) : Exception($"{what} was not found.");
