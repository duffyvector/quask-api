using System;
using Abp.Application.Services.Dto;
using System.ComponentModel.DataAnnotations;

namespace vectorapp.crm.Dtos;

public class GetCampaignAudienceForEditOutput
{
    public CreateOrEditCampaignAudienceDto CampaignAudience { get; set; }

		public string ContactFirstName { get; set;}

		public string CampaignName { get; set;}

		public string UserSurname { get; set;}



}
