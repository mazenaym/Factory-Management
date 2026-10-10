using Microsoft.AspNetCore.Mvc.ModelBinding.Metadata;

namespace PlasticFactoryManagement.Helpers;
public class FormStringMetadata : IDisplayMetadataProvider
{
    public void CreateDisplayMetadata(DisplayMetadataProviderContext context)
    {
        if (context.Key.ModelType == typeof(string))
            context.DisplayMetadata.ConvertEmptyStringToNull = false;
    }
}
