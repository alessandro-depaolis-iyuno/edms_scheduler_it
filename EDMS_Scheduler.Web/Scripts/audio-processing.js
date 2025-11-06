$(document).ready(function () {
    // Inizializzazione DataTables
    var videoTable = null;
    var extractionTable = null;
    var transcriptionTable = null;

    // Variabile per memorizzare i risultati della trascrizione
    var transcriptionResults = [];

    // Gestione Step 1: Caricamento Video
    $('#btnLoadVideos').click(function () {
        var folderPath = $('#folderPath').val().trim();

        if (!folderPath) {
            showAlert('danger', 'Inserire il percorso della cartella');
            return;
        }

        var $btn = $(this);
        $btn.prop('disabled', true).html('<i class="fas fa-spinner fa-spin"></i> Caricamento...');

        $.post('/AudioProcessing/LoadVideos', { folderPath: folderPath })
            .done(function (response) {
                if (response.success) {
                    displayVideos(response.videos);
                    showAlert('success', `Trovati ${response.videoCount} video`);
                } else {
                    showAlert('danger', response.message);
                }
            })
            .fail(function () {
                showAlert('danger', 'Errore durante il caricamento dei video');
            })
            .always(function () {
                $btn.prop('disabled', false).html('<i class="fas fa-folder-open"></i> Carica Video');
            });
    });

    // Visualizza lista video
    function displayVideos(videos) {
        $('#videoListContainer').removeClass('d-none');

        var tbody = $('#videoTableBody');
        tbody.empty();

        videos.forEach(function (video) {
            var row = `
                <tr>
                    <td><input type="checkbox" class="video-checkbox" data-path="${video.filePath}" ${video.isSelected ? 'checked' : ''}></td>
                    <td>${video.fileName}</td>
                    <td>${video.fileSize}</td>
                    <td>${video.duration}</td>
                </tr>
            `;
            tbody.append(row);
        });

        if (videoTable) {
            videoTable.destroy();
        }

        videoTable = $('#videoTable').DataTable({
            //language: {
            //    url: '//cdn.datatables.net/plug-ins/1.10.25/i18n/Italian.json'
            //},
            pageLength: 10
        });
    }

    // Gestione checkbox "Seleziona tutti"
    $('#selectAll').change(function () {
        $('.video-checkbox').prop('checked', $(this).is(':checked'));
    });

    // Gestione Step 2: Estrazione Audio
    $('#btnExtractAudio').click(function () {
        var selectedVideos = [];
        $('.video-checkbox:checked').each(function () {
            selectedVideos.push($(this).data('path'));
        });

        if (selectedVideos.length === 0) {
            showAlert('warning', 'Selezionare almeno un video');
            return;
        }

        var $btn = $(this);
        $btn.prop('disabled', true);

        // Mostra Step 2
        $('.wizard-step').addClass('d-none');
        $('#step2').removeClass('d-none');
        updateProgressBar(2);

        // Reset progress
        updateExtractionProgress(0);

        $.post('/AudioProcessing/ExtractAudio', { selectedVideos: selectedVideos })
            .done(function (response) {
                if (response.success) {
                    displayExtractionResults(response.results);
                    $('#processedCount').text(response.results.length);
                    $('#successCount').text(response.successCount);
                    $('#errorCount').text(response.failureCount);
                    $('#extractionResults').removeClass('d-none');
                    updateExtractionProgress(100);
                } else {
                    showAlert('danger', response.message);
                }
            })
            .fail(function () {
                showAlert('danger', 'Errore durante l\'estrazione audio');
            })
            .always(function () {
                $btn.prop('disabled', false);
            });
    });

    // Visualizza risultati estrazione
    function displayExtractionResults(results) {
        var tbody = $('#extractionTableBody');
        tbody.empty();

        results.forEach(function (result) {
            var statusIcon = result.success ?
                '<i class="fas fa-check-circle text-success"></i>' :
                '<i class="fas fa-times-circle text-danger"></i>';

            var row = `
                <tr>
                    <td>${result.sourceVideo}</td>
                    <td>${result.outputAudio || '-'}</td>
                    <td>${statusIcon} ${result.error || 'Completato'}</td>
                    <td>${result.processingTime.toFixed(2)}s</td>
                </tr>
            `;
            tbody.append(row);
        });

        if (extractionTable) {
            extractionTable.destroy();
        }

        extractionTable = $('#extractionTable').DataTable({
            language: {
                url: '//cdn.datatables.net/plug-ins/1.10.25/i18n/Italian.json'
            },
            pageLength: 10
        });
    }

    // Gestione Step 3: Trascrizione
    $('#btnTranscribe').click(function () {
        var $btn = $(this);
        $btn.prop('disabled', true);

        // Mostra Step 3
        $('.wizard-step').addClass('d-none');
        $('#step3').removeClass('d-none');
        updateProgressBar(3);

        // Reset progress
        updateTranscriptionProgress(0);

        $.post('/AudioProcessing/Transcribe')
            .done(function (response) {
                if (response.success) {
                    // Memorizza i risultati nella variabile globale
                    transcriptionResults = response.results;

                    displayTranscriptionResults(response.results);
                    updateTranscriptionProgress(100);
                } else {
                    showAlert('danger', response.message);
                }
            })
            .fail(function () {
                showAlert('danger', 'Errore durante la trascrizione');
            })
            .always(function () {
                $btn.prop('disabled', false);
            });
    });

    // Visualizza risultati trascrizione
    function displayTranscriptionResults(results) {
        var tbody = $('#transcriptionTableBody');
        tbody.empty();

        results.forEach(function (result) {
            var statusIcon = result.success ?
                '<i class="fas fa-check-circle text-success"></i>' :
                '<i class="fas fa-times-circle text-danger"></i>';

            var row = `
                <tr>
                    <td>${result.audioFile}</td>
                    <td>${result.segmentCount || 0}</td>
                    <td>${statusIcon} ${result.error || 'Completato'}</td>
                    <td>
                        <button class="btn btn-sm btn-info view-transcription" data-file="${result.audioFile}">
                            <i class="fas fa-eye"></i> Visualizza
                        </button>
                    </td>
                </tr>
            `;
            tbody.append(row);
        });

        if (transcriptionTable) {
            transcriptionTable.destroy();
        }

        transcriptionTable = $('#transcriptionTable').DataTable({
            language: {
                url: '//cdn.datatables.net/plug-ins/1.10.25/i18n/Italian.json'
            },
            pageLength: 10
        });
    }

    // Gestione click sui bottoni "Visualizza trascrizione"
    $(document).on('click', '.view-transcription', function () {
        var audioFile = $(this).data('file');

        // Trova il result corrispondente al file audio
        var result = transcriptionResults.find(function (r) {
            return r.audioFile === audioFile;
        });

        if (result && result.segments && result.segments.length > 0) {
            showTranscriptionModal(audioFile, result.segments);
        } else {
            showAlert('warning', 'Nessun segmento trovato per questo file audio');
        }
    });

    // Funzione per mostrare la modale con la trascrizione
    function showTranscriptionModal(audioFile, segments) {
        // Rimuovi modale esistente se presente
        $('#transcriptionModal').remove();

        // Calcola l'altezza massima per la modale (90% dell'altezza della finestra)
        var maxHeight = $(window).height() * 0.9;
        var modalBodyHeight = maxHeight - 150; // Sottrai spazio per header e footer

        var modalHtml = `
            <div class="modal fade" id="transcriptionModal" tabindex="-1" role="dialog" aria-labelledby="transcriptionModalLabel" aria-hidden="true">
                <div class="modal-dialog modal-lg" role="document" style="max-height: ${maxHeight}px;">
                    <div class="modal-content" style="max-height: 100%;">
                        <div class="modal-header">
                            <h5 class="modal-title" id="transcriptionModalLabel">${audioFile}</h5>
                            <button type="button" class="close" data-dismiss="modal" aria-label="Close">
                                <span aria-hidden="true">&times;</span>
                            </button>
                        </div>
                        <div class="modal-body" style="max-height: ${modalBodyHeight}px; overflow: hidden; padding: 0;">
                            <div class="table-responsive" style="height: 100%;">
                                <table class="table table-striped table-sm" id="segmentsTable">
                                    <thead>
                                        <tr>
                                            <th>Time In</th>
                                            <th>Time Out</th>
                                            <th>Testo</th>
                                        </tr>
                                    </thead>
                                    <tbody id="segmentsTableBody">
                                    </tbody>
                                </table>
                            </div>
                        </div>
                        <div class="modal-footer">
                            <button type="button" class="btn btn-secondary" data-dismiss="modal">Chiudi</button>
                        </div>
                    </div>
                </div>
            </div>
        `;

        // Aggiungi la modale al DOM
        $('body').append(modalHtml);

        // Popola la tabella con i segmenti
        var tbody = $('#segmentsTableBody');
        segments.forEach(function (segment) {
            var timeIn = formatTimeCode(segment.TimeCodeIn);
            var timeOut = formatTimeCode(segment.TimeCodeOut);

            var row = `
                <tr>
                    <td>${timeIn}</td>
                    <td>${timeOut}</td>
                    <td>${segment.Text}</td>
                </tr>
            `;
            tbody.append(row);
        });

        // Mostra la modale prima di inizializzare DataTable
        $('#transcriptionModal').modal('show');

        // Inizializza DataTable dopo che la modale è stata mostrata
        $('#transcriptionModal').on('shown.bs.modal', function () {
            // Inizializza DataTable per la tabella dei segmenti
            var table = $('#segmentsTable').DataTable({
                paging: false, // Disabilita la paginazione
                scrollY: modalBodyHeight - 50, // Imposta l'altezza per lo scroll verticale
                scrollCollapse: true,
                fixedHeader: true, // Abilita FixedHeader
                autoWidth: false, // Disabilita il calcolo automatico delle larghezze
                order: [[0, 'asc']], // Ordina per Time In
                dom: 'Bfrtip',
                buttons: [
                    {
                        extend: 'excel',
                        text: 'Esporta Excel',
                        filename: 'segments_data',
                        className: 'btn btn-success',
                        exportOptions: {
                            // Opzionale: esporta solo le colonne visibili
                            columns: ':visible'
                        }
                    }
                ],
                columnDefs: [
                    { width: "15%", targets: 0 },
                    { width: "15%", targets: 1 },
                    { width: "70%", targets: 2 }
                ]
            });

            // Forza il ricalcolo delle colonne dopo un breve ritardo
            setTimeout(function () {
                table.columns.adjust().draw();
            }, 100);
        });

        // Pulisci la modale quando viene chiusa
        $('#transcriptionModal').on('hidden.bs.modal', function () {
            $(this).remove();
        });
    }

    // Funzione per formattare il timecode
    function formatTimeCode(timeCode) {
        var hours = String(timeCode.Hours || 0).padStart(2, '0');
        var minutes = String(timeCode.Minutes || 0).padStart(2, '0');
        var seconds = String(timeCode.Seconds || 0).padStart(2, '0');
        return `${hours}:${minutes}:${seconds}`;
    }

    // Gestione ricerca
    $('#btnSearch').click(function () {
        var searchText = $('#searchText').val().trim();
        var minConfidence = $('#minConfidence').val() / 100;

        if (!searchText) {
            showAlert('warning', 'Inserire il testo da cercare');
            return;
        }

        var $btn = $(this);
        $btn.prop('disabled', true).html('<i class="fas fa-spinner fa-spin"></i> Ricerca...');

        $.post('/AudioProcessing/Search', {
            searchText: searchText,
            minConfidence: minConfidence
        })
            .done(function (response) {
                if (response.success) {
                    displaySearchResults(response.results);
                    showAlert('info', `Trovate ${response.matchCount} corrispondenze`);
                } else {
                    showAlert('danger', response.message);
                }
            })
            .fail(function () {
                showAlert('danger', 'Errore durante la ricerca');
            })
            .always(function () {
                $btn.prop('disabled', false).html('<i class="fas fa-search"></i> Cerca');
            });
    });

    // Visualizza risultati ricerca
    function displaySearchResults(results) {
        $('#searchResults').removeClass('d-none');
        var container = $('#searchResultsContainer');
        container.empty();

        if (results.length === 0) {
            container.html('<p class="text-muted">Nessun risultato trovato</p>');
            return;
        }

        results.forEach(function (result) {
            var card = $('<div class="card mb-3">');
            var cardHeader = $(`<div class="card-header">${result.audioFile}</div>`);
            var cardBody = $('<div class="card-body">');

            var table = $('<table class="table table-sm">');
            var thead = $(`
                <thead>
                    <tr>
                        <th>Time In</th>
                        <th>Time Out</th>
                        <th>Testo</th>
                        <th>Similarità</th>
                    </tr>
                </thead>
            `);
            var tbody = $('<tbody>');

            result.matches.forEach(function (match) {
                var row = $(`
                    <tr>
                        <td>${match.timeIn}</td>
                        <td>${match.timeOut}</td>
                        <td>${match.text}</td>
                        <td>${match.similarity}</td>
                    </tr>
                `);
                tbody.append(row);
            });

            table.append(thead).append(tbody);
            cardBody.append(table);
            card.append(cardHeader).append(cardBody);
            container.append(card);
        });
    }

    // Gestione download trascrizioni
    $('#btnDownloadTranscriptions').click(function () {
        window.location.href = '/AudioProcessing/DownloadTranscriptions';
    });

    // Gestione nuova elaborazione
    $('#btnRestart').click(function () {
        if (confirm('Sei sicuro di voler iniziare una nuova elaborazione?')) {
            window.location.reload();
        }
    });

    // Aggiornamento slider confidenza
    $('#minConfidence').on('input', function () {
        $('#confidenceValue').text($(this).val());
    });

    // Funzioni helper
    function updateProgressBar(step) {
        $('.progress-bar').each(function (index) {
            if (index < step) {
                $(this).addClass('bg-success');
            } else {
                $(this).removeClass('bg-success');
            }
        });
    }

    function updateExtractionProgress(percent) {
        $('#extractionProgress .progress-bar')
            .css('width', percent + '%')
            .text(percent + '%');
    }

    function updateTranscriptionProgress(percent) {
        $('#transcriptionProgress .progress-bar')
            .css('width', percent + '%')
            .text(percent + '%');
    }

    function showAlert(type, message) {
        var alert = $(`
            <div class="alert alert-${type} alert-dismissible fade show" role="alert">
                ${message}
                <button type="button" class="close" data-dismiss="alert">
                    <span>&times;</span>
                </button>
            </div>
        `);

        $('.container').prepend(alert);

        setTimeout(function () {
            alert.alert('close');
        }, 5000);
    }
});