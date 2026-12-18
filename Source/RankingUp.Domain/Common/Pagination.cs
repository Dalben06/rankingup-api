namespace RankingUp.Domain.Common
{
    public class Pagination<T>
    {
        public ICollection<T> Datasource { get; set; }
        public int TotalItems { get; set; }
        public int CurrentPage { get; set; }
        public int ItemsPerPage { get; set; }
        public int TotalPages
        {
            get => this.TotalItems > 0 && this.ItemsPerPage > 0
                ? (int)Math.Ceiling((double)this.TotalItems / this.ItemsPerPage)
                : 0;
        }


        public Pagination()
        {
            this.CurrentPage = 1;
            this.ItemsPerPage = 15;
            this.Datasource = new List<T>();
        }
    }
}
