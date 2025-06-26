namespace EDMS_Scheduler.Infrastructure.Migrations
{
    using System;
    using System.Data.Entity.Migrations;
    
    public partial class serviceposition : DbMigration
    {
        public override void Up()
        {
            AddColumn("dbo.Services", "Position", c => c.Int(nullable: false));
        }
        
        public override void Down()
        {
            DropColumn("dbo.Services", "Position");
        }
    }
}
