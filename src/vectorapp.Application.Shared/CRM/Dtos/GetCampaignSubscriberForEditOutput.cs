using System;
using Abp.Application.Services.Dto;
using System.ComponentModel.DataAnnotations;

namespace vectorapp.crm.Dtos;

public class GetCampaignSubscriberForEditOutput
{
    public CreateOrEditCampaignSubscriberDto CampaignSubscriber { get; set; }

		public string ContactFirstName { get; set;}

		public string UserName { get; set;}



}
