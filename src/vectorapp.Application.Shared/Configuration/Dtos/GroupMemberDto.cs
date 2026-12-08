


using System;
using Abp.Application.Services.Dto;

namespace vectorapp.Configuration.Dtos;

public class GroupMemberDto : EntityDto<Guid>
{

		 public long UserId { get; set; }

		 		 public Guid GroupId { get; set; }

		 
}
