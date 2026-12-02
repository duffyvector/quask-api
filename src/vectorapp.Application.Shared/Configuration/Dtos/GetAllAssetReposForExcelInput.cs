using Abp.Application.Services.Dto;
using System;
using System.Collections.Generic;
using vectorapp.DataExporting;


namespace vectorapp.Configuration.Dtos;

public class GetAllAssetReposForExcelInput: IExcelColumnSelectionInput
{
    public string Filter { get; set; }
    public List<string> SelectedColumns { get; set; }
		public string NameFilter { get; set; }

		public string ContentTypeFilter { get; set; }

		public string UrlFilter { get; set; }

		public string DescriptionFilter { get; set; }

		public string CategoryFilter { get; set; }



}
