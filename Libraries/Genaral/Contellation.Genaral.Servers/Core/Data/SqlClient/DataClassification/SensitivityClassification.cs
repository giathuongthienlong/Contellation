using Contellation.Genaral.Enums.Server;
using System.Collections.ObjectModel;

namespace Core.Data.SqlClient.DataClassification
{
    public sealed class Label
    {
        public string Name { get; private set; }

        public string Id { get; private set; }

        public Label(string name, string id)
        {
            Name = name;
            Id = id;
        }
    }

    public sealed class InformationType
    {
        public string Name { get; private set; }

        public string Id { get; private set; }

        public InformationType(string name, string id)
        {
            Name = name;
            Id = id;
        }
    }

    public sealed class SensitivityProperty
    {
        public Label Label { get; private set; }

        public InformationType InformationType { get; private set; }

        public SensitivityRank SensitivityRank { get; private set; }

        public SensitivityProperty(Label label, InformationType informationType, SensitivityRank sensitivityRank = SensitivityRank.NOT_DEFINED) // Default to NOT_DEFINED for backwards compatibility
        {
            Label = label;
            InformationType = informationType;
            SensitivityRank = sensitivityRank;
        }
    }

    public sealed class ColumnSensitivity
    {
        public ReadOnlyCollection<SensitivityProperty> SensitivityProperties { get; private set; }

        public ColumnSensitivity(IList<SensitivityProperty> sensitivityProperties)
        {
            SensitivityProperties = new ReadOnlyCollection<SensitivityProperty>(sensitivityProperties);
        }
    }

    public sealed class SensitivityClassification
    {
        public ReadOnlyCollection<Label> Labels { get; private set; }

        public ReadOnlyCollection<InformationType> InformationTypes { get; private set; }

        public SensitivityRank SensitivityRank { get; private set; }

        public ReadOnlyCollection<ColumnSensitivity> ColumnSensitivities { get; private set; }

        public SensitivityClassification(IList<Label> labels, IList<InformationType> informationTypes, IList<ColumnSensitivity> columnSensitivity, SensitivityRank sensitivityRank = SensitivityRank.NOT_DEFINED) // Default to NOT_DEFINED for backwards compatibility
        {
            Labels = new ReadOnlyCollection<Label>(labels);
            InformationTypes = new ReadOnlyCollection<InformationType>(informationTypes);
            ColumnSensitivities = new ReadOnlyCollection<ColumnSensitivity>(columnSensitivity);
            SensitivityRank = sensitivityRank;
        }
    }
}
