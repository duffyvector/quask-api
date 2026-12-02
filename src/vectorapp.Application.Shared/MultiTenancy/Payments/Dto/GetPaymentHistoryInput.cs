using Abp.Runtime.Validation;
using vectorapp.Common;
using vectorapp.Dto;

namespace vectorapp.MultiTenancy.Payments.Dto;

public class GetPaymentHistoryInput : PagedAndSortedInputDto, IShouldNormalize
{
    public void Normalize()
    {
        if (string.IsNullOrEmpty(Sorting))
        {
            Sorting = "CreationTime";
        }

        Sorting = DtoSortingHelper.ReplaceSorting(Sorting, s =>
        {
            return s.Replace("editionDisplayName", "Edition.DisplayName");
        });
    }
}

