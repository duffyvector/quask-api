using System;
using Abp.Application.Services.Dto;
using System.ComponentModel.DataAnnotations;

namespace vectorapp.crm.Dtos;

public class GetCampaignActionForEditOutput
{
    public CreateOrEditCampaignActionDto CampaignAction { get; set; }

		public string HTMLTemplateName { get; set;}

		public string MessageTemplateName { get; set;}

		public string UserName { get; set;}

		public string CampaignName { get; set;}

		public string CampaignName1 { get; set;}

		public string GroupName { get; set;}



}
