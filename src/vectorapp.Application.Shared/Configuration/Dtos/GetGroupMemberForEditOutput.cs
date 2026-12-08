using System;
using Abp.Application.Services.Dto;
using System.ComponentModel.DataAnnotations;

namespace vectorapp.Configuration.Dtos;

public class GetGroupMemberForEditOutput
{
    public CreateOrEditGroupMemberDto GroupMember { get; set; }

		public string UserSurname { get; set;}

		public string GroupName { get; set;}



}
