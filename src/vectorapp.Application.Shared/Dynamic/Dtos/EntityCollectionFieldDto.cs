namespace vectorapp.Dynamic.Dtos;

/// <summary>
/// Describes the compact item shape returned for a collection-backed dynamic field.
/// </summary>
public class EntityCollectionFieldDto
{
    public string ValueField { get; set; } = "value";

    public string LabelField { get; set; } = "label";

    public string PrimaryField { get; set; } = "isPrimary";
}
