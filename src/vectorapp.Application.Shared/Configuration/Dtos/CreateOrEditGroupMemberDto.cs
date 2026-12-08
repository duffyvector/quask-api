


using System;
using Abp.Application.Services.Dto;
using System.ComponentModel.DataAnnotations;

namespace vectorapp.Configuration.Dtos;

public class CreateOrEditGroupMemberDto : EntityDto<Guid?>
{

		 public long UserId { get; set; }
		 
		 		 public Guid GroupId { get; set; }
		 
		 
}
