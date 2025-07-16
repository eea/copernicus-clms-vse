namespace EEA.CLMS.VSE.Services;

public class ProductLayerConfigurationParameters
{
    public ProductLayerConfigurationParameters(string filePath)
    {
        FilePath = filePath;
    }

    public string FilePath { get; set; }
}
