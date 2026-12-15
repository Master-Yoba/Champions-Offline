using System;
using System.Collections.Generic;

namespace MarvelChampions.Web.Shared.Contracts;

public class RulesCoverageDto
{
	public string RulesVersion { get; set; } = "";

	public DateTime AuditedOn { get; set; }

	public List<RuleEntryDto> Framework { get; set; } = new List<RuleEntryDto>();

	public List<RuleEntryDto> Glossary { get; set; } = new List<RuleEntryDto>();

	public List<RuleEntryDto> Rulings { get; set; } = new List<RuleEntryDto>();

	public int CardsTotal { get; set; }

	public int CardsInEngine { get; set; }

	public List<ProductCoverageDto> Products { get; set; } = new List<ProductCoverageDto>();
}
