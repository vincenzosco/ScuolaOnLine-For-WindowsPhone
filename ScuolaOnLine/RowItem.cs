using System;

namespace ScuolaOnLine
{
    /// <summary>Riga mostrata in ModulePage, con l'eventuale dettaglio da aprire.</summary>
    public sealed class RowItem
    {
        public string Title { get; set; }
        public string Subtitle { get; set; }
        public string Meta { get; set; }
        public string Badge { get; set; }

        public string DetailModule { get; set; }
        public string DetailId { get; set; }
        public string DetailTitle { get; set; }

        public string LinkUrl { get; set; }
        public string DocumentId { get; set; }

        public bool HasDetail
        {
            get { return !String.IsNullOrEmpty(DetailModule) && !String.IsNullOrEmpty(DetailId); }
        }

        public bool HasLink
        {
            get { return !String.IsNullOrEmpty(LinkUrl); }
        }
    }
}
