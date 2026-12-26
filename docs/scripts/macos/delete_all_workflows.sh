# bash example using curl
TOKEN=""
OWNER="pabllopf"
REPO="Alis"
PER_PAGE=100  # maximum number of runs per page

PAGE=1
while true; do
  echo "Fetching page $PAGE..."
  # get the workflow runs for this page
  runs=$(curl -s -H "Authorization: token $TOKEN" \
    "https://api.github.com/repos/$OWNER/$REPO/actions/runs?per_page=$PER_PAGE&page=$PAGE" \
    | jq -r '.workflow_runs[].id')

  # if there are no runs, we are done
  if [ -z "$runs" ]; then
    echo "No more runs found. Done!"
    break
  fi

  # delete each run
  for run_id in $runs; do
    echo "Deleting run $run_id..."
    response=$(curl -s -o /dev/null -w "%{http_code}" -X DELETE \
      -H "Authorization: token $TOKEN" \
      "https://api.github.com/repos/$OWNER/$REPO/actions/runs/$run_id")

    if [ "$response" -eq 204 ]; then
      echo "✅ Deleted run $run_id"
    else
      echo "⚠️ Could not delete run $run_id (HTTP $response), skipping..."
    fi
  done

  PAGE=$((PAGE+1))
done