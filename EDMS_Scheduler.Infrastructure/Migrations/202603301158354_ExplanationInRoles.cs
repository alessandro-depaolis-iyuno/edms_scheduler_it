namespace EDMS_Scheduler.Infrastructure.Migrations
{
    using System;
    using System.Data.Entity.Migrations;
    
    public partial class ExplanationInRoles : DbMigration
    {
        public override void Up()
        {
            AddColumn("dbo.Ruoli", "Explanation", c => c.String());
        }
        
        public override void Down()
        {
            DropColumn("dbo.Ruoli", "Explanation");
        }
    }
}
