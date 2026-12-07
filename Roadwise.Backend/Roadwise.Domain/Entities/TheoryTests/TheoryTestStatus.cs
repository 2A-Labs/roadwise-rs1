namespace Roadwise.Domain.Entities.TheoryTests;

/// <summary>Lifecycle of a theory test. A new test always starts as Draft.</summary>
public enum TheoryTestStatus
{
    Draft = 0,
    Published = 1,
    Unpublished = 2
}
