using System;
using Abp.Application.Services.Dto;
using System.ComponentModel.DataAnnotations;

namespace vectorapp.crm.Dtos;

public class GetTextMessageOutboxForEditOutput
{
    public CreateOrEditTextMessageOutboxDto TextMessageOutbox { get; set; }

		public string ConnectionName { get; set;}



}
