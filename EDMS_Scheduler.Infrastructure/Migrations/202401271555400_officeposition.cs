namespace EDMS_Scheduler.Infrastructure.Migrations
{
    using System;
    using System.Data.Entity.Migrations;
    
    public partial class officeposition : DbMigration
    {
        public override void Up()
        {
            AddColumn("dbo.Offices", "Position", c => c.Int(nullable: false));
        }
        
        public override void Down()
        {
            DropColumn("dbo.Offices", "Position");
        }
    }
}
