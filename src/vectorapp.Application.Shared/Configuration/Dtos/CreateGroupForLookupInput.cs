


using System;
using System.ComponentModel.DataAnnotations;

namespace vectorapp.Configuration.Dtos;

public class CreateGroupForLookupInput
{

		[Required]
		[StringLength(GroupConsts.MaxNameLength, MinimumLength = GroupConsts.MinNameLength)]
		public string Name { get; set; }

		
}
