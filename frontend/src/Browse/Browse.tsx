import React, { useCallback } from 'react';
import Alert from 'Components/Alert';
import LoadingIndicator from 'Components/Loading/LoadingIndicator';
import FilterMenu from 'Components/Menu/FilterMenu';
import PageContent from 'Components/Page/PageContent';
import PageContentBody from 'Components/Page/PageContentBody';
import PageToolbar from 'Components/Page/Toolbar/PageToolbar';
import PageToolbarButton from 'Components/Page/Toolbar/PageToolbarButton';
import PageToolbarSection from 'Components/Page/Toolbar/PageToolbarSection';
import Table from 'Components/Table/Table';
import TableBody from 'Components/Table/TableBody';
import TableOptionsModalWrapper from 'Components/Table/TableOptions/TableOptionsModalWrapper';
import TablePager from 'Components/Table/TablePager';
import { align, icons, kinds } from 'Helpers/Props';
import { TableOptionsChangePayload } from 'typings/Table';
import translate from 'Utilities/String/translate';
import {
  setBrowseOptions,
  setBrowseSort,
  useBrowseOptions,
} from './browseOptionsStore';
import BrowseRow from './BrowseRow';
import useBrowseReleases, { FILTERS } from './useBrowseReleases';

function Browse() {
  const { columns, selectedFilterKey, sortKey, sortDirection, pageSize } =
    useBrowseOptions();

  const {
    records: items,
    totalPages,
    totalRecords,
    isFetching,
    isLoading,
    isFetched,
    error,
    page,
    goToPage,
    refresh,
    isRefreshing,
  } = useBrowseReleases();

  const isLoadingFirstPage =
    (isFetching || isLoading || isRefreshing) && !isFetched;
  const hasError = !!error;
  const isPopulated = isFetched && !hasError;

  const handleRefreshPress = useCallback(() => {
    refresh();
  }, [refresh]);

  const handleFirstPagePress = useCallback(() => {
    goToPage(1);
  }, [goToPage]);

  const handlePreviousPagePress = useCallback(() => {
    goToPage(Math.max(page - 1, 1));
  }, [goToPage, page]);

  const handleNextPagePress = useCallback(() => {
    goToPage(Math.min(page + 1, totalPages));
  }, [goToPage, page, totalPages]);

  const handleLastPagePress = useCallback(() => {
    goToPage(totalPages);
  }, [goToPage, totalPages]);

  const handlePageSelect = useCallback(
    (pageNumber: number) => {
      goToPage(pageNumber);
    },
    [goToPage]
  );

  const handleFilterSelect = useCallback(
    (selectedFilterKey: string | number) => {
      setBrowseOptions({ selectedFilterKey });
      goToPage(1);
    },
    [goToPage]
  );

  const handleSortPress = useCallback((sortKey: string) => {
    setBrowseSort({ sortKey });
  }, []);

  const handleTableOptionChange = useCallback(
    (payload: TableOptionsChangePayload) => {
      setBrowseOptions(payload);

      if (payload.pageSize) {
        goToPage(1);
      }
    },
    [goToPage]
  );

  return (
    <PageContent title={translate('BrowseReleases')}>
      <PageToolbar>
        <PageToolbarSection>
          <PageToolbarButton
            label={translate('Refresh')}
            iconName={icons.REFRESH}
            isSpinning={isFetching || isRefreshing}
            onPress={handleRefreshPress}
          />
        </PageToolbarSection>

        <PageToolbarSection alignContent={align.RIGHT}>
          <TableOptionsModalWrapper
            columns={columns}
            pageSize={pageSize}
            maxPageSize={200}
            onTableOptionChange={handleTableOptionChange}
          >
            <PageToolbarButton
              label={translate('Options')}
              iconName={icons.TABLE}
            />
          </TableOptionsModalWrapper>

          <FilterMenu
            alignMenu={align.RIGHT}
            selectedFilterKey={selectedFilterKey}
            filters={FILTERS}
            customFilters={[]}
            onFilterSelect={handleFilterSelect}
          />
        </PageToolbarSection>
      </PageToolbar>

      <PageContentBody>
        {isLoadingFirstPage ? <LoadingIndicator /> : null}

        {!isLoadingFirstPage && hasError ? (
          <Alert kind={kinds.DANGER}>
            {translate('BrowseReleasesLoadError')}
          </Alert>
        ) : null}

        {isPopulated && !items.length ? (
          <Alert kind={kinds.INFO}>{translate('BrowseReleasesEmpty')}</Alert>
        ) : null}

        {isPopulated && !!items.length ? (
          <div>
            <Table
              columns={columns}
              pageSize={pageSize}
              sortKey={sortKey}
              sortDirection={sortDirection}
              onTableOptionChange={handleTableOptionChange}
              onSortPress={handleSortPress}
            >
              <TableBody>
                {items.map((item) => {
                  return (
                    <BrowseRow
                      key={`${item.indexerId}-${item.guid}`}
                      columns={columns}
                      {...item}
                    />
                  );
                })}
              </TableBody>
            </Table>

            <TablePager
              page={page}
              totalPages={totalPages}
              totalRecords={totalRecords}
              isFetching={isFetching}
              onFirstPagePress={handleFirstPagePress}
              onPreviousPagePress={handlePreviousPagePress}
              onNextPagePress={handleNextPagePress}
              onLastPagePress={handleLastPagePress}
              onPageSelect={handlePageSelect}
            />
          </div>
        ) : null}
      </PageContentBody>
    </PageContent>
  );
}

export default Browse;
