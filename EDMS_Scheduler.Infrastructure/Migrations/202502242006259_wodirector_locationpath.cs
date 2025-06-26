namespace EDMS_Scheduler.Infrastructure.Migrations
{
    using System;
    using System.Data.Entity.Migrations;
    
    public partial class wodirector_locationpath : DbMigration
    {
        public override void Up()
        {
            AddColumn("dbo.Progetti", "MediaLocation", c => c.String());
        }
        
        public override void Down()
        {
            DropColumn("dbo.Progetti", "MediaLocation");
        }
    }
}
