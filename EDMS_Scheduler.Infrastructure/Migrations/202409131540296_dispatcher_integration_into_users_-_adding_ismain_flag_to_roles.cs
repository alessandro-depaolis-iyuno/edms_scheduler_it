namespace EDMS_Scheduler.Infrastructure.Migrations
{
    using System;
    using System.Data.Entity.Migrations;
    
    public partial class dispatcher_integration_into_users__adding_ismain_flag_to_roles : DbMigration
    {
        public override void Up()
        {
            CreateTable(
                "dbo.UserHistory",
                c => new
                    {
                        IdUserHistory = c.Int(nullable: false, identity: true),
                        LastAccess = c.DateTime(nullable: false),
                        Description = c.String(),
                        IdUser = c.Int(nullable: false),
                    })
                .PrimaryKey(t => t.IdUserHistory)
                .ForeignKey("dbo.Users", t => t.IdUser, cascadeDelete: true)
                .Index(t => t.IdUser);
            
            AddColumn("dbo.Users", "FullName", c => c.String());
            AddColumn("dbo.Users", "DispatcherJwtToken", c => c.String());
            AddColumn("dbo.Users", "DispatcherSubscription", c => c.Boolean(nullable: false));
            AddColumn("dbo.Users", "DispatcherRoles", c => c.String());
            AddColumn("dbo.TransferDetails", "episodes", c => c.String());
            AddColumn("dbo.Ruoli", "isMain", c => c.Boolean(nullable: false));
        }
        
        public override void Down()
        {
            DropForeignKey("dbo.UserHistory", "IdUser", "dbo.Users");
            DropIndex("dbo.UserHistory", new[] { "IdUser" });
            DropColumn("dbo.Ruoli", "isMain");
            DropColumn("dbo.TransferDetails", "episodes");
            DropColumn("dbo.Users", "DispatcherRoles");
            DropColumn("dbo.Users", "DispatcherSubscription");
            DropColumn("dbo.Users", "DispatcherJwtToken");
            DropColumn("dbo.Users", "FullName");
            DropTable("dbo.UserHistory");
        }
    }
}
