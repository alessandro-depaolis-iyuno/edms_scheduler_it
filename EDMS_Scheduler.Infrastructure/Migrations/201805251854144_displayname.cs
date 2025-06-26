namespace EDMS_Scheduler.Infrastructure.Migrations
{
    using System;
    using System.Data.Entity.Migrations;
    
    public partial class displayname : DbMigration
    {
        public override void Up()
        {
            AddColumn("dbo.Progetti", "DisplayName", c => c.String());
        }
        
        public override void Down()
        {
            DropColumn("dbo.Progetti", "DisplayName");
        }
    }
}
