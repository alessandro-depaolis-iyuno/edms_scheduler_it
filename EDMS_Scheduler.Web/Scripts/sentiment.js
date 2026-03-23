/// <reference path="jquery-1.10.2.js" />

// ============================================================
//  Social Sentiment Analysis - Dashboard JS
//  Requires: jQuery 1.x+ (bundled in MVC 5), Bootstrap 3
//  Calls: SocialSentimentAnalysis API (POST /api/Sentiment/analyze)
// ============================================================
var SentimentDashboard = (function () {

    // API base URL - set from the view via data attribute
    var _apiBaseUrl = '';

    // All collected posts for filtering
    var _allPosts = [];

    // ----------------------------------------------------------
    //  HELPERS
    // ----------------------------------------------------------
    function getIconClass(network) {
        var map = {
            'Reddit': 'sn-icon-reddit',
            'Twitter': 'sn-icon-twitter',
            'TikTok': 'sn-icon-tiktok',
            'Instagram': 'sn-icon-instagram',
            'Facebook': 'sn-icon-facebook'
        };
        return 'sn-icon ' + (map[network] || '');
    }

    function sentimentClass(sentiment) {
        return (sentiment || 'neutral').toLowerCase();
    }

    function formatNumber(n) {
        if (n >= 1000000) return (n / 1000000).toFixed(1) + 'M';
        if (n >= 1000) return (n / 1000).toFixed(1) + 'K';
        return n;
    }

    function formatDate(dateStr) {
        if (!dateStr) return '-';
        var d = new Date(dateStr);
        var mm = ['Jan', 'Feb', 'Mar', 'Apr', 'May', 'Jun',
                  'Jul', 'Aug', 'Sep', 'Oct', 'Nov', 'Dec'];
        var min = ('0' + d.getMinutes()).slice(-2);
        return mm[d.getMonth()] + ' ' + d.getDate() + ', ' + d.getHours() + ':' + min;
    }

    function pct(val) {
        return Math.round((val || 0) * 100) + '%';
    }

    function escapeHtml(text) {
        return $('<span>').text(text || '').html();
    }

    // ----------------------------------------------------------
    //  BUILD: Network card HTML
    // ----------------------------------------------------------
    function buildNetworkCard(r) {
        var scoreColor = r.averageScore > 0.15 ? '#4ecdc4'
                       : (r.averageScore < -0.15 ? '#e74c5e' : '#95a5b5');
        var scoreSign = r.averageScore > 0 ? '+' : '';

        var body = '';
        if (r.hasErrors) {
            body = '<div class="network-error">' +
                '<span class="glyphicon glyphicon-warning-sign"></span> ' +
                escapeHtml(r.errorMessage || 'Error fetching data') +
                '</div>';
        } else {
            body =
                '<div style="display:flex;align-items:baseline;gap:10px;">' +
                    '<div class="network-score" style="color:' + scoreColor + '">' +
                        scoreSign + r.averageScore.toFixed(2) +
                    '</div>' +
                    '<div class="network-score-label">avg score</div>' +
                '</div>' +
                buildMiniBar('Positive', 'positive', r.positivePercentage) +
                buildMiniBar('Neutral', 'neutral', r.neutralPercentage) +
                buildMiniBar('Negative', 'negative', r.negativePercentage);
        }

        return '<div class="col-md-4 col-sm-6">' +
            '<div class="network-card">' +
                '<div class="network-card-header">' +
                    '<span class="network-name">' +
                        '<span class="' + getIconClass(r.socialNetwork) + '"></span> ' +
                        escapeHtml(r.socialNetwork) +
                    '</span>' +
                    '<span class="network-posts-count">' + r.totalPosts + ' posts</span>' +
                '</div>' +
                body +
            '</div>' +
        '</div>';
    }

    function buildMiniBar(label, cls, pctVal) {
        return '<div class="mini-bars">' +
            '<div class="mini-bar-row">' +
                '<span class="mini-bar-dot ' + cls + '"></span>' +
                '<span class="mini-bar-text">' + label + '</span>' +
                '<div class="mini-bar-track">' +
                    '<div class="mini-bar-fill ' + cls + '" style="width:' + Math.round(pctVal) + '%"></div>' +
                '</div>' +
                '<span class="mini-bar-pct">' + Math.round(pctVal) + '%</span>' +
            '</div>' +
        '</div>';
    }

    // ----------------------------------------------------------
    //  BUILD: Posts table
    // ----------------------------------------------------------
    function renderPostsTable(posts) {
        var html = '';
        $.each(posts, function (i, ps) {
            var sCls = sentimentClass(ps.sentiment);
            var engagement = (ps.post.likeCount || 0) + (ps.post.replyCount || 0);
            html +=
                '<tr>' +
                    '<td><span class="' + getIconClass(ps.post.source) + ' sn-icon-sm"></span></td>' +
                    '<td class="post-content" title="' + escapeHtml(ps.post.content) + '">' +
                        escapeHtml(ps.post.content) +
                    '</td>' +
                    '<td><span class="badge-sentiment badge-' + sCls + '">' +
                        escapeHtml(ps.sentiment) + '</span></td>' +
                    '<td>' + pct(ps.scores.positive) + '</td>' +
                    '<td>' + pct(ps.scores.neutral) + '</td>' +
                    '<td>' + pct(ps.scores.negative) + '</td>' +
                    '<td>' + formatNumber(engagement) + '</td>' +
                    '<td>' + formatDate(ps.post.publishedAt) + '</td>' +
                '</tr>';
        });

        if (!html) {
            html = '<tr><td colspan="8" style="text-align:center;color:#5a5f6e;padding:30px;">' +
                   'No posts available</td></tr>';
        }
        $('#posts-table-body').html(html);
    }

    // ----------------------------------------------------------
    //  RENDER: Full results
    // ----------------------------------------------------------
    function renderResults(data) {

        // Overall sentiment
        var sCls = sentimentClass(data.overallSentiment);
        $('#overall-sentiment')
            .attr('class', 'overall-sentiment ' + sCls)
            .text((data.overallSentiment || 'N/A').toUpperCase());
        $('#overall-query').text(data.query);
        $('#overall-posts').text(data.totalPostsAnalyzed + ' posts analyzed');
        $('#overall-time').text(formatDate(data.analyzedAt));

        // Overall bars
        var oP  = Math.round((data.overallScores.positive || 0) * 100);
        var oNe = Math.round((data.overallScores.neutral  || 0) * 100);
        var oNg = Math.round((data.overallScores.negative || 0) * 100);
        $('#bar-positive').css('width', oP + '%');   $('#val-positive').text(oP + '%');
        $('#bar-neutral').css('width', oNe + '%');    $('#val-neutral').text(oNe + '%');
        $('#bar-negative').css('width', oNg + '%');   $('#val-negative').text(oNg + '%');

        // Network cards
        var cardsHtml = '';
        $.each(data.results || [], function (i, r) {
            cardsHtml += buildNetworkCard(r);
        });
        $('#network-cards').html(cardsHtml);

        // Collect all posts
        _allPosts = [];
        $.each(data.results || [], function (i, r) {
            $.each(r.topPosts || [], function (j, ps) {
                _allPosts.push(ps);
            });
        });

        // Filter tabs
        var tabsHtml = '<button class="btn active" data-filter="all">All</button>';
        $.each(data.results || [], function (i, r) {
            if (!r.hasErrors && r.totalPosts > 0) {
                tabsHtml += '<button class="btn" data-filter="' + r.socialNetwork + '">' +
                    '<span class="' + getIconClass(r.socialNetwork) + ' sn-icon-sm"></span> ' +
                    escapeHtml(r.socialNetwork) +
                    '</button>';
            }
        });
        $('#posts-filter-tabs').html(tabsHtml);

        // Render posts table
        renderPostsTable(_allPosts);

        $('#results-area').show();
    }

    // ----------------------------------------------------------
    //  API CALL
    // ----------------------------------------------------------
    function analyze() {
        var query = $.trim($('#txtQuery').val());
        if (!query) {
            alert('Please enter a query.');
            return;
        }

        var networks = [];
        $('.network-toggle input:checked').each(function () {
            networks.push($(this).val());
        });
        if (networks.length === 0) {
            alert('Select at least one network.');
            return;
        }

        var maxPosts = parseInt($('#ddlMaxPosts').val(), 10) || 20;

        // Show loading
        $('#results-area').hide();
        $('#error-area').hide();
        $('#loading-area').show();
        $('#loading-networks-text').text('Querying: ' + networks.join(', '));
        $('#btnAnalyze').prop('disabled', true)
            .html('<span class="glyphicon glyphicon-refresh"></span> Analyzing...');

        $.ajax({
            url: _apiBaseUrl + '/api/Sentiment/analyze',
            method: 'POST',
            contentType: 'application/json',
            data: JSON.stringify({
                query: query,
                networks: networks,
                maxPostsPerNetwork: maxPosts,
                daysBack: 7
            }),
            timeout: 120000, // 2 min timeout (social APIs can be slow)
            success: function (data) {
                $('#loading-area').hide();
                renderResults(data);
                resetButton();
            },
            error: function (xhr) {
                $('#loading-area').hide();
                var msg = 'Unknown error';
                if (xhr.responseJSON && xhr.responseJSON.error) {
                    msg = xhr.responseJSON.error;
                } else if (xhr.statusText) {
                    msg = xhr.status + ' - ' + xhr.statusText;
                }
                $('#error-area').html(
                    '<div class="alert alert-danger">' +
                    '<strong>Error:</strong> ' + escapeHtml(msg) +
                    '</div>'
                ).show();
                resetButton();
            }
        });
    }

    function resetButton() {
        $('#btnAnalyze').prop('disabled', false)
            .html('<span class="glyphicon glyphicon-search"></span> Analyze');
    }

    // ----------------------------------------------------------
    //  INIT
    // ----------------------------------------------------------
    function init(apiBaseUrl) {
        _apiBaseUrl = (apiBaseUrl || '').replace(/\/+$/, '');

        // Analyze button click
        $('#btnAnalyze').on('click', function () {
            analyze();
        });

        // Enter key on query input
        $('#txtQuery').on('keypress', function (e) {
            if (e.which === 13) {
                e.preventDefault();
                analyze();
            }
        });

        // Posts filter tabs (delegated event)
        $(document).on('click', '#posts-filter-tabs .btn', function () {
            $('#posts-filter-tabs .btn').removeClass('active');
            $(this).addClass('active');

            var filter = $(this).data('filter');
            if (filter === 'all') {
                renderPostsTable(_allPosts);
            } else {
                var filtered = $.grep(_allPosts, function (p) {
                    return p.post.source === filter;
                });
                renderPostsTable(filtered);
            }
        });
    }

    // Public API
    return { init: init };

})();
