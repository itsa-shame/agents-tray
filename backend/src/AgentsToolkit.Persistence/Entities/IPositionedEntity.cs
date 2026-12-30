namespace AgentsToolkit.Persistence.Entities;

/// <summary>A row of an ordered table: its place among the others, from 0.</summary>
internal interface IPositionedEntity
{
    int Position { get; set; }
}
